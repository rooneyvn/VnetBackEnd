using System.Collections.Generic;
using AspNetCoreRateLimit;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json.Serialization;

namespace VNET_KAFKA_HANDLE;

public class Startup
{
	public IConfiguration Configuration { get; }

	public Startup(IConfiguration configuration)
	{
		Configuration = configuration;
	}

	public void ConfigureServices(IServiceCollection services)
	{
		services.AddCors(delegate(CorsOptions options)
		{
			options.AddDefaultPolicy(delegate(CorsPolicyBuilder builder)
			{
				builder.WithOrigins().AllowAnyOrigin().AllowAnyHeader()
					.AllowAnyMethod();
			});
		});
		services.AddDistributedMemoryCache();
		services.AddMvc(delegate(MvcOptions options)
		{
			options.EnableEndpointRouting = false;
		});
		services.AddControllers().AddNewtonsoftJson(delegate(MvcNewtonsoftJsonOptions options)
		{
			options.SerializerSettings.ContractResolver = new DefaultContractResolver();
		});
		services.AddMemoryCache();
		services.Configure(delegate(IpRateLimitOptions options)
		{
			options.EnableEndpointRateLimiting = true;
			options.StackBlockedRequests = false;
			options.HttpStatusCode = 429;
			options.RealIpHeader = "X-Real-IP";
			options.ClientIdHeader = "X-ClientId";
			options.GeneralRules = new List<RateLimitRule>();
		});
		services.AddSingleton<IIpPolicyStore, MemoryCacheIpPolicyStore>();
		services.AddSingleton<IRateLimitCounterStore, MemoryCacheRateLimitCounterStore>();
		services.AddSingleton<IRateLimitConfiguration, RateLimitConfiguration>();
		services.AddSingleton<IProcessingStrategy, AsyncKeyLockProcessingStrategy>();
		services.AddInMemoryRateLimiting();
	}

	public void Configure(IApplicationBuilder app, IWebHostEnvironment env)
	{
		if (env.IsDevelopment())
		{
			app.UseDeveloperExceptionPage();
		}
		else
		{
			app.UseHsts();
		}
		app.UseForwardedHeaders(new ForwardedHeadersOptions
		{
			ForwardedHeaders = (ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto)
		});
		app.UseCors();
		app.UseIpRateLimiting();
		app.UseMvc();
	}
}
