using System.Reflection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Pugling.Api.Controllers;
using Pugling.Api.Controllers.Student;

namespace Pugling.Api.Tests;

/// <summary>
/// B-1321 AK 1: the request limit of a homework hand-in follows <c>Media:MaxUploadBytes</c>. Measured at the filter, not
/// through the in-process server: that server enforces no request body size, so a request there could never show the limit.
/// </summary>
public class HomeworkUploadLimitTests
{
    private sealed class BodySize(bool readOnly) : IHttpMaxRequestBodySizeFeature
    {
        public bool IsReadOnly => readOnly;

        public long? MaxRequestBodySize { get; set; } = 30_000_000;
    }

    private static (DefaultHttpContext Context, BodySize Size) Run(long maxUploadBytes, bool readOnly = false)
    {
        var services = new ServiceCollection().AddSingleton(new MediaOptions { MaxUploadBytes = maxUploadBytes }).BuildServiceProvider();
        var filter = (IResourceFilter)new HomeworkUploadLimitAttribute().CreateInstance(services);
        var http = new DefaultHttpContext();
        var size = new BodySize(readOnly);
        http.Features.Set<IHttpMaxRequestBodySizeFeature>(size);
        var context = new ResourceExecutingContext(new ActionContext(http, new RouteData(), new ActionDescriptor()),
            [], new List<IValueProviderFactory>());
        filter.OnResourceExecuting(context);
        return (http, size);
    }

    /// <summary>
    /// Raised to 11 MB, the request may carry five such photos plus 1 MB of framing (56 MB), more than the former fixed 51 MB.
    /// Red when the bound is fixed again or ignores the configuration.
    /// </summary>
    [Fact]
    public void Anfragegrenze_Folgt_Der_Konfiguration()
    {
        var (_, size) = Run(11L * 1024 * 1024);
        Assert.Equal(5 * 11L * 1024 * 1024 + 1024 * 1024, size.MaxRequestBodySize);
    }

    /// <summary>
    /// The form is read with the same bound per section, so a single file between the per-file limit and the bound reaches
    /// the per-file check (<c>media_upload_too_large</c>) instead of failing model binding. Red when the form limits are not set.
    /// </summary>
    [Fact]
    public void Formular_Liest_Mit_Derselben_Grenze()
    {
        var (http, _) = Run(200 * 1024);
        var form = Assert.IsType<FormFeature>(http.Features.Get<IFormFeature>());
        var options = (FormOptions)typeof(FormFeature).GetField("_options", BindingFlags.NonPublic | BindingFlags.Instance)!.GetValue(form)!;
        Assert.Equal(5 * 200L * 1024 + 1024 * 1024, options.MultipartBodyLengthLimit);
    }

    /// <summary>A server that fixed its body size (the request has started) keeps it - as the framework's own filter does.</summary>
    [Fact]
    public void Feste_Grenze_Des_Servers_Bleibt()
    {
        var (_, size) = Run(11L * 1024 * 1024, readOnly: true);
        Assert.Equal(30_000_000, size.MaxRequestBodySize);
    }

    /// <summary>The hand-in carries this filter and no fixed bound beside it. Red when a fixed attribute comes back.</summary>
    [Fact]
    public void Abgabe_Traegt_Die_Grenze_Aus_Der_Konfiguration()
    {
        var submit = typeof(MyHomeworkController).GetMethod(nameof(MyHomeworkController.Submit))!;
        Assert.NotNull(submit.GetCustomAttribute<HomeworkUploadLimitAttribute>());
        Assert.Null(submit.GetCustomAttribute<RequestSizeLimitAttribute>());
        Assert.Null(submit.GetCustomAttribute<RequestFormLimitsAttribute>());
    }
}
