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

