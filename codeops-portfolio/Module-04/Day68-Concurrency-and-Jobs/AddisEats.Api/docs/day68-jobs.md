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

