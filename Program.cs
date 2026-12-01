    using System.Diagnostics;
    using System.Globalization;
    using Microsoft.AspNetCore.HttpOverrides;
    using Prometheus;
    using thomasmack.dev.Backend;

    namespace thomasmack.dev
    {
        public class Program
        {
            public static void Main(string[] args)
            {
                var builder = WebApplication.CreateBuilder(args);

                builder.Services.AddRouting(options =>
                {
                    options.LowercaseUrls = true;
                    options.LowercaseQueryStrings = true;
                });
                builder.Services.AddRazorPages();

                builder.Services.Configure<SmtpSettings>(
                    builder.Configuration.GetSection("SmtpSettings")
                );

                builder.Services.AddTransient<IEmailService, EmailService>();
                builder.Services.AddMemoryCache();

                builder.Services.Configure<ForwardedHeadersOptions>(options =>
                {
                    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
                    options.KnownIPNetworks.Clear();
                    options.KnownProxies.Clear();
                });

                var app = builder.Build();

                app.UseForwardedHeaders();

                // Prometheus metrics at /metrics, only on the internal port 9091
                // (the tunnel only reaches 8080).
                app.UseMetricServer(9091);

                // Access log, one line per request in combined log format plus
                // duration, for the Grafana dashboard (Loki):
                // IP - - [dd/MMM/yyyy:HH:mm:ss +0000] "GET /path HTTP/1.1" 200 1234 "referer" "agent" 12ms
                app.Use(async (context, next) =>
                {
                    var started = Stopwatch.GetTimestamp();
                    try
                    {
                        await next();
                    }
                    finally
                    {
                        var request = context.Request;
                        var ms = (long)Stopwatch.GetElapsedTime(started).TotalMilliseconds;
                        var time = DateTime.UtcNow.ToString("dd/MMM/yyyy:HH:mm:ss", CultureInfo.InvariantCulture);
                        var bytes = context.Response.ContentLength?.ToString(CultureInfo.InvariantCulture) ?? "-";
                        var referer = request.Headers.Referer.ToString().Replace("\"", "");
                        var agent = request.Headers.UserAgent.ToString().Replace("\"", "");
                        Console.Out.WriteLine(
                            $"{context.Connection.RemoteIpAddress} - - [{time} +0000] \"{request.Method} {request.Path}{request.QueryString} {request.Protocol}\" {context.Response.StatusCode} {bytes} \"{referer}\" \"{agent}\" {ms}ms");
                    }
                });

                if (!app.Environment.IsDevelopment())
                {
                    app.UseExceptionHandler("/Error");
                    app.UseHsts();
                }

                app.UseHttpsRedirection();
                app.UseRouting();
                app.UseHttpMetrics();
                app.UseStatusCodePagesWithReExecute("/Error");
                app.UseAuthorization();

                app.MapGet("/index", () => Results.Redirect("/", permanent: true));

                app.MapStaticAssets();
                app.MapRazorPages()
                   .WithStaticAssets();

                app.MapFallbackToPage("/Error");

                app.Run();
            }
        }
    }
