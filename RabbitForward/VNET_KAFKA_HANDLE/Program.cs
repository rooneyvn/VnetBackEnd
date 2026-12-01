using System.IO;
using System.Threading.Tasks;
using System.Timers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Hosting;
using VNET_KAFKA_HANDLE.Utils;

namespace VNET_KAFKA_HANDLE;

public class Program
{
	private static Timer aTimer;

	public static SysConf sysConfig;

	public static void Main(string[] args)
	{
		JobSchedule.Init();
		Directory.CreateDirectory("logs");
		Directory.CreateDirectory("error_messages");
		sysConfig = new SysConf("config.txt");
		CreateTimer();
		if (!string.IsNullOrEmpty(sysConfig.RABBIT_USERNAME))
		{
			new RabbitConnect().Connect();
		}
		else if (!string.IsNullOrEmpty(sysConfig.KAFKA_USERNAME))
		{
			new KafkaConnect().startConnection();
		}
		CreateHostBuilder(args).Build().Run();
	}

	private static void CreateTimer()
	{
		aTimer = new Timer();
		aTimer.Interval = 1000.0;
		aTimer.Elapsed += TimerAction;
		aTimer.AutoReset = true;
		aTimer.Enabled = true;
	}

	private static void TimerAction(object source, ElapsedEventArgs e)
	{
		foreach (string taskname in JobSchedule.taskList.Keys)
		{
			if (JobSchedule.taskList[taskname].Status != TaskStatus.Running)
			{
				JobSchedule.RunTask(taskname);
			}
		}
	}

	public static IHostBuilder CreateHostBuilder(string[] args)
	{
		return Host.CreateDefaultBuilder(args).ConfigureWebHostDefaults(delegate(IWebHostBuilder webBuilder)
		{
			webBuilder.UseStartup<Startup>().UseUrls("http://" + sysConfig.HOST + ":" + sysConfig.PORT + "/");
		});
	}
}
