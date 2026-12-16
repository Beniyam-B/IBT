# Day 68: concurrency and background jobs

Evidence and decisions for the Day 68 exercises. Everything here is a discipline about *when* work happens and *what else is happening at the same time*: a job that outlives its request, two requests touching one number, and a process that has to stop.
## Exercise 2: a bounded queue and a worker, first attempt

- `JobQueue` wraps a `Channel<IJob>` created with `CreateBounded(1000)` and `FullMode = Wait`, so a producer waits when the queue is full instead of the queue growing without limit. `IJob` is a name and a `RunAsync(services, ct)`.
- `NotificationWorker` is a `BackgroundService` that reads the channel. My first version asked for `IOrderService` in its constructor, because the work it will do needs services like that.

**What happened when the app started:**

```
Unhandled exception. System.AggregateException: Some services are not able to be constructed (Error while validating the service descriptor 'ServiceType: Microsoft.Extensions.Hosting.IHostedService Lifetime: Singleton ImplementationType: AddisEats.Api.Jobs.NotificationWorker': Cannot consume scoped service 'AddisEats.A...
```

The app exited at startup: **True**. (If this says False the dependency check was off.)

## Exercise 3: the lifetime mismatch

A hosted service is created once and lives for the whole process, so it is a **singleton**. `IOrderService` is **scoped**: one instance per request, disposed at the end of it. A singleton that holds a scoped service would keep one request's instance alive for the whole lifetime of the process (a stale `DbContext` in Module 5), so the container refuses at startup. (There is no `DbContext` in this project yet, so the scoped service in the example is `IOrderService`; the error and the fix are identical.)

**The fix:** inject `IServiceScopeFactory`, and for each job call `CreateScope()` in a `using`, resolve what the job needs from `scope.ServiceProvider`, and let the scope dispose when the job ends. One bad job is caught and counted, so it cannot stop the worker. Jobs run with bounded concurrency (`MaxConcurrent` = 4) using `Parallel.ForEachAsync`, which suits slow I/O-bound work; `Parallel.For` would block threads.
## Exercise 4: notifications leave the request

`OrderNotificationHandler` (Day 65) and `ComplaintClassificationHandler` (Day 67) now only put a job on the bounded queue. `OrderNotificationProcessor` (the notification matrix, unchanged) runs in the worker, in its own scope. The event bus queue from Day 65 is bounded too. Every email and SMS send was made to take **one second**, like a slow provider; an order placement sends three messages (the customer's email and SMS, and the restaurant's email).

| | Time |
|---|---|
| Before: the same notification work done inside the request (a design with no queue) | **3216 ms** |
| After: `POST /api/v1/orders` (201 returned, the work queued) | **247 ms** |
| Another request while the worker was sending | 10 ms |
| The three messages finished, in the background | 3532 ms after the request began |

*How "before" was measured, stated plainly:* Day 65 already put the sending behind an in-memory queue, so there is no real "before" in the history. It is simulated by awaiting the very same work inside a development-only request (`/api/v1/debug/jobs/notify-inline`). The work and the one-second provider are identical in both rows; only where it runs differs.

After the run the worker had started 1 job(s), 1 succeeded and 0 failed. A job that fails is caught, counted and logged, and the worker carries on.

## Exercise 7: no blocking on async work

A search of every C# file in the solution (136 files, build output excluded) for `.Result`, `.Wait(` and `.GetAwaiter().GetResult()`. The plain search matched 5 lines. All 5 were `ctx.Result` or `context.Result` in the MVC filters (Auth\OrderAccess.cs:57, Auth\OrderAccess.cs:74, Common\Filters\AuditActionFilter.cs:44, Common\Filters\ProblemShapeFilter.cs:12, Common\Filters\RejectUnknownQueryParametersFilter.cs:26), which is the `Result` property of a filter context, the action result a filter returns instead of running the action. It is not `Task<T>.Result` and blocks nothing, so I excluded those names and searched again: **0** blocking calls.

Blocking a thread on async work deadlocks under some synchronization contexts and starves the thread pool under load, which is what turns one slow dependency into a whole-application outage. Every wait in this code is an `await`; the workers use `Parallel.ForEachAsync` and never `Parallel.For` for slow I/O.

## Before the fixes: three first versions

| Behaviour | What happened |
|---|---|
| Sweeper: an old orphan, a fresh orphan, and a referenced photo that is 3 hours old (upload returned 201) | deleted: **old-orphan.jpg**; left on disk: (the referenced photo, 3 hours old), fresh-orphan.jpg; a second sweep deleted 0 |
| Fifty requests at once, each adding to the shared counter | expected **50000000**, got **22494323** (1 attempt(s)) |
| A job that carries `HttpContext.RequestAborted` | 09:52:45.416 demo job did its work | 09:52:45.424 ok demo |
| Stopping the application (the sweeper waits an hour between sweeps) | **10206 ms**, clean: True |

## Exercises 5, 6 and 8: before and after

| | Before | After |
|---|---|---|
| Shutdown | 10206 ms | **326 ms** |
| 50 concurrent requests on one counter | 22494323 of 50000000 (27505677 updates lost) | **150000000 of 150000000** |
| A job that carried the request's token | 09:52:45.416 demo job did its work | 14:59:09.892 demo job did its work | 14:59:09.893 ok demo |
| Sweeper (old orphan, fresh orphan, referenced photo) | deleted old-orphan.jpg | deleted old-orphan.jpg; a second sweep deleted 0 |

### Exercise 5: the sweeper and the stopping token

The sweeper wakes every hour, deletes files on disk that no photo row refers to, and keeps anything younger than an hour (it may be mid-upload). A referenced photo three hours old was kept, a three-hour-old orphan was deleted, a fresh orphan was kept, and a second sweep deleted nothing, so it is safe to repeat. A failed sweep is caught and logged so one bad run cannot end the loop, and the file names are never logged, only the count.

The first version waited with `Task.Delay(hour)` and no token. A delay that ignores the token cannot be interrupted, so when the host asked it to stop it waited for the full shutdown budget (10 seconds here, set explicitly; the default is 30) and then gave up on it: **10206 ms**. Passing the stopping token to every `await` in a background loop made the same shutdown take **326 ms**. In production an unresponsive service means a deployment that hangs.

### Exercise 6: the counter

`_count++` is three steps: read the value, add one, write it back. Two threads can both read 41, both write 42, and one increment is lost. Fifty concurrent requests (each adding the same amount) should have produced 50000000 and produced 22494323. `Interlocked.Increment` is one atomic step, and the same fifty requests produced exactly 150000000. A `lock` would also work; `Interlocked` is cheaper for a single number.

Shared mutable state in this solution, and what guards it: `AiUsage`, `JobStats`, `SendFaults` (Interlocked); `ComplaintStore`, `NotificationStore`, `UserStore`, `AiStandin` (a lock); `PreferenceStore`, `ClassificationCache`, `PhotoStore` (concurrent dictionaries). The one gap I know of is `SeedData.Orders`, a plain list that `OrderService` changes under its own private lock but that some readers (the order-access filter, the digest job) read without it; the digest job copies it with a retry, and Module 5's database removes the problem.

### Exercise 8: never capture the request's token

`HttpContext.RequestAborted` belongs to the request. It is cancelled when the client disconnects and when the request finishes, which is the moment the response was sent, long before a queued job starts. A job that carried it was cancelled before it did its work (09:52:45.416 demo job did its work). **A background job must never capture a request-scoped token.** It uses the token the worker gives it (the host's stopping token, cancelled only at shutdown), or its own timeout. The fixed job completed: 14:59:09.892 demo job did its work | 14:59:09.893 ok demo.

## Capstone: the scheduled digest

`RestaurantDigestService` sleeps until 21:00 in Addis Ababa, then queues one `DigestJob` per restaurant. The next run is computed from the clock each time (so a late run does not drift the schedule), and the job is keyed by restaurant and date through the notification dispatcher, so running it twice sends one email. A restaurant with nothing delivered gets nothing, because a digest of nothing is noise.

| If it were this moment (UTC) | Addis Ababa time | The digest next runs at (Addis time) |
|---|---|---|
| 2026-12-08 12:00:00Z | 2026-12-08 15:00 | 2026-12-08 21:00 (2026-12-08 18:00:00Z) |
| 2026-12-08 17:59:00Z | 2026-12-08 20:59 | 2026-12-08 21:00 (2026-12-08 18:00:00Z) |
| 2026-12-08 18:00:00Z | 2026-12-08 21:00 | 2026-12-09 21:00 (2026-12-09 18:00:00Z) |

An order was placed, accepted and delivered; the digest was then triggered (32 jobs queued, one per restaurant). The restaurant's owner received **1** digest email: "1 order(s) were delivered on 16 December 2026, worth 370.00 ETB in total.". Triggering it a second time left **1**, so it is safe to repeat. Jobs run: 68 succeeded, 0 failed. Final graceful shutdown: **7167 ms**.

## Capstone checklist

| Requirement | Result |
|---|---|
| Every job is in the job map, with a trigger, a deadline, a loss rule and a failure rule | Yes (README) |
| Notifications leave the request | Yes: the response took 247 ms against 3216 ms when the work is done inside the request (a provider taking 1 s per send) |
| Every queue is bounded | Yes: the job queue and the event queue are `CreateBounded(1000)` |
| Scoped services reach singletons only through `IServiceScopeFactory` | Yes: one scope per job; the first attempt failed at startup and the error is recorded |
| The stopping token reaches every `await` in a background loop | Yes: 0 `Task.Delay` calls without a token; shutdown took 7167 ms |
| No `.Result` or `.Wait()` anywhere | Yes: 0 found in 136 files |
| Shared mutable state is guarded | Yes, with one documented gap (`SeedData.Orders`, until the database) |
| A request's token is never captured by a job | Yes (exercise 8) |

