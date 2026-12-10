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
