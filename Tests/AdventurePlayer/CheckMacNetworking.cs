using System;
using System.Configuration;
using System.IO;
using System.Net;
using System.Net.Configuration;
using System.Runtime.InteropServices;

// Run with the editor's Mono against the finished player's assemblies and config.
// Construct requests only. No sockets, credentials or backend are needed.
class CheckMacNetworking
{
    static void Main()
    {
        var managed = Environment.GetEnvironmentVariable("MONO_PATH");
        var config = Environment.GetEnvironmentVariable("MONO_CFG_DIR");
        if (typeof(WebRequest).Assembly.Location != Path.Combine(managed, "System.dll") ||
            RuntimeEnvironment.SystemConfigurationFile != Path.Combine(config, "mono/4.5/machine.config") ||
            !File.Exists(RuntimeEnvironment.SystemConfigurationFile))
            throw new InvalidOperationException("Expected the Mac player's System.dll and machine.config");

        foreach (var scheme in new[] { "https", "http" })
        {
            if (!(WebRequest.Create(scheme + "://localhost/") is HttpWebRequest))
                throw new InvalidOperationException("Invalid web request for " + scheme);
        }

        var requests = (WebRequestModulesSection)ConfigurationManager.GetSection("system.net/webRequestModules");
        foreach (WebRequestModuleElement item in requests.WebRequestModules)
        {
            if (item.Type == null || !(Activator.CreateInstance(item.Type, true) is IWebRequestCreate))
                throw new InvalidOperationException("Missing request handler for " + item.Prefix);
            Console.WriteLine("Request handler OK " + item.Prefix);
        }

        var auth = (AuthenticationModulesSection)ConfigurationManager.GetSection("system.net/authenticationModules");
        foreach (AuthenticationModuleElement item in auth.AuthenticationModules)
        {
            var type = Type.GetType(item.Type, true);
            if (!(Activator.CreateInstance(type, true) is IAuthenticationModule))
                throw new InvalidOperationException("Invalid authentication handler " + type.FullName);
            Console.WriteLine("Authentication handler OK " + type.FullName);
        }
        Console.WriteLine("ADVENTURE_MAC_NETWORK_OK");
    }
}
