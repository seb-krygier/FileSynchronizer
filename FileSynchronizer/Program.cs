using FileSynchronizer;
using Quartz;
using Quartz.Impl;
using Serilog;

InitializeLogger();

var scheduler = await ScheduleSynchronizationJob(SetMainFolderPath(), SetReplicaFolderPath(), SetSynchronizationIntervals());

while (true)
{
    Console.WriteLine("Synchronization is now ON.");
    Console.WriteLine("Type 'CLOSE' to end synchronization and close the application");
    var input = Console.ReadLine();
    if (input == "CLOSE")
    {
        await scheduler.Shutdown();
        break;
    }
}

return;

void InitializeLogger()
{
    Log.Logger = new LoggerConfiguration()
        .Enrich.FromLogContext()
        .WriteTo.Console()
        .WriteTo.File("log.txt")
        .CreateLogger();
}

string SetMainFolderPath()
{
    var mainFolderSet = false;
    var synchronizedPath = "";
    
    while (!mainFolderSet)
    {
        Console.WriteLine("Please provide absolute path to an existing folder you want to be synchronized.");
        synchronizedPath = Console.ReadLine() ?? string.Empty;
        Log.Logger.Information("Provided main folder path: {Path}", synchronizedPath);

        if (Directory.Exists(synchronizedPath))
        {
            Log.Information("Main folder set. Path: {Path}", synchronizedPath);
            mainFolderSet = true;
            continue;
        }
        Console.WriteLine("Provided folder does not exist, please try again.");
        Log.Error("User provided path to main folder that does not exist. Provided path {Path}", synchronizedPath);
    }
    return synchronizedPath;
}

string SetReplicaFolderPath()
{
    var replicaFolderSet = false;
    var replicaPath = "";
    while (!replicaFolderSet)
    {
        Console.WriteLine("Please provide absolute path to the folder you want the files to be synchronized to:");
        replicaPath = Console.ReadLine() ?? string.Empty;

        Log.Logger.Information("Provided replica folder path: {Path}", replicaPath);

        if (Directory.Exists(replicaPath))
        {
            Log.Information("Provided replica folder set. {Path}", replicaPath);
            replicaFolderSet = true;
            continue;      
        }
        Console.WriteLine("Provided folder does not exist, please try again.");
        Log.Error("User provided path to replica folder that does not exist. Provided path {Path}", replicaPath);
    }
    return replicaPath;
}

int SetSynchronizationIntervals()
{
    var intervalsSet = false;
    var intervalsInSeconds = 0;
    while (!intervalsSet)
    {
        Console.WriteLine("Provide synchronization time intervals in seconds:");
        var intervalsInput = Console.ReadLine();

        if (int.TryParse(intervalsInput, out intervalsInSeconds))
        {
            Log.Logger.Information("Synchronization intervals: {IntervalsInSeconds}", intervalsInSeconds);
            intervalsSet = true;
            continue;      
        }
        Console.WriteLine("Incorrect value provided, please try again.");
        Log.Error("User provided incorrect value as intervals in seconds. Provided value {intervalsInput}", intervalsInput);
    }

    return intervalsInSeconds;
}

async Task<IScheduler> ScheduleSynchronizationJob(string synchronizedPath, string replicaPath, int intervalsInSeconds)
{
    StdSchedulerFactory factory = new StdSchedulerFactory();
    IScheduler newScheduler = await factory.GetScheduler();

    await newScheduler.Start();

    IJobDetail synchronizeJob = JobBuilder.Create<SynchronizeJob>().WithIdentity("SynchronizeJob", "SynchronizeGroup").Build();

    synchronizeJob.JobDataMap.Add("synchronizedPath", synchronizedPath);
    synchronizeJob.JobDataMap.Add("replicaPath", replicaPath);

    ITrigger trigger = TriggerBuilder.Create().WithIdentity("SynchronizeTrigger", "SynchronizeGroup").StartNow().WithSimpleSchedule(x => x.WithIntervalInSeconds(intervalsInSeconds).RepeatForever()).Build();

    await newScheduler.ScheduleJob(synchronizeJob, trigger);
    return newScheduler;
}



