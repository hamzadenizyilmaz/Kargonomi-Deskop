using System.Reflection;
using System.Runtime.InteropServices;
using KargonomiDesktop.Abstractions;
using KargonomiDesktop.Api;
using Microsoft.Web.WebView2.Core;

namespace KargonomiDesktop.Hosting;

internal sealed class RuntimeInfo : IRuntimeInfo
{
    public string AppVersion { get; } =
        (typeof(RuntimeInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "0.0.0").Split('+')[0];

    public string DotNetVersion => Environment.Version.ToString();

    public string WebViewVersion
    {
        get
        {
            try
            {
                return CoreWebView2Environment.GetAvailableBrowserVersionString();
            }
            catch (WebView2RuntimeNotFoundException)
            {
                return "Yok";
            }
        }
    }

    public string OsVersion => RuntimeInformation.OSDescription;

    public string ApiHost => ApiTransport.ApiHost;
}
