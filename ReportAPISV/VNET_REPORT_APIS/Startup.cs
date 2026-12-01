using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using Microsoft.AspNetCore.Mvc.NewtonsoftJson;
using VNET_REPORT_APIS.Middlewares;

namespace VNET_REPORT_APIS;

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
				builder.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod();
			});
		});
		services.AddDistributedMemoryCache();
		services.AddMvc(options =>
		{
			options.EnableEndpointRouting = false;
		});
		services.AddControllers().AddNewtonsoftJson(options =>
		{
			options.SerializerSettings.ContractResolver = new DefaultContractResolver();
			options.SerializerSettings.Converters.Add(new CustomDateTimeConverter());
		});
		services.AddMemoryCache();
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
		app.UseMiddleware<TokenVerifier>(Array.Empty<object>());
		app.UseMvc();
	}
}
