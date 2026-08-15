using GigPlanner.Worker;

var builder = WorkerHost.CreateBuilder(args);
await builder.Build().RunAsync();
