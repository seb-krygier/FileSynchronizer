using System.Security.Cryptography;
using Quartz;
using Serilog;

namespace FileSynchronizer;

public class SynchronizeJob : IJob
{
    public async Task Execute(IJobExecutionContext context)
    {
        var synchronizedPath = context.JobDetail.JobDataMap.GetString("synchronizedPath");
        if (synchronizedPath == null)
        {
            Log.Error("Main folder path is not set.");   
            throw new ArgumentNullException(nameof(synchronizedPath), "Main folder path is not set.");  
        }
        
        var replicaPath = context.JobDetail.JobDataMap.GetString("replicaPath");
        if (replicaPath == null)
        {
            Log.Error("Replica folder path is not set.");
            throw new ArgumentNullException(nameof(replicaPath), "Replica folder path is not set."); 
        }
        
        var filesFromMainFolder = new Dictionary<string, byte[]>();
        foreach (var file in Directory.GetFiles(synchronizedPath))
        {
            using var md5 = MD5.Create();
            await using var stream = File.OpenRead(file);
            var hash = await md5.ComputeHashAsync(stream);
            filesFromMainFolder.Add(file.Split('\\').Last(), hash);
        }
        var filesFromReplicaFolder = new Dictionary<string, byte[]>();

        foreach (var file in Directory.GetFiles(replicaPath))
        {
            using var md5 = MD5.Create();
            await using var stream = File.OpenRead(file);
            var hash = await md5.ComputeHashAsync(stream);
            filesFromReplicaFolder.Add(file.Split('\\').Last(), hash);
        }

        foreach (var file in filesFromMainFolder)
        {
            if (filesFromReplicaFolder.All(f => f.Key != file.Key) || !filesFromReplicaFolder.Any(f => f.Value.SequenceEqual(file.Value)))
            {
                if (filesFromReplicaFolder.ContainsKey(file.Key))
                {
                    Log.Information("Updating file {File} in replica folder", file.Key);
                    File.Copy(synchronizedPath + '\\' + file.Key, replicaPath + "\\" + file.Key, true);
                    filesFromReplicaFolder[file.Key] = filesFromMainFolder[file.Key];   
                }
                else
                {
                    Log.Information("Copying file {File} to replica folder", file.Key);
                    File.Copy(synchronizedPath + '\\' + file.Key, replicaPath + "\\" + file.Key);
                }
            }
        }

        foreach (var file in filesFromReplicaFolder)
        {
            if (filesFromMainFolder.All(f => f.Key != file.Key) || !filesFromMainFolder.Any(f => f.Value.SequenceEqual(file.Value)))
            {
                Log.Information("Deleting file {File} from replica folder", file.Key);
                File.Delete(replicaPath + "\\" + file.Key);
            }   
        }    
    }
}