using System;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Newtonsoft.Json.Serialization;
using SEHO_RENEW_BACKEND.Middlewares;

namespace VNET_AT_Backend;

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
		services.AddMvc(delegate(MvcOptions options)
		{
			options.EnableEndpointRouting = false;
		});
		services.AddDistributedMemoryCache();
		services.AddControllers().AddNewtonsoftJson(delegate(MvcNewtonsoftJsonOptions options)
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
		app.UseHttpsRedirection();
		app.UseMvc();
	}
}
