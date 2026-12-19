using System;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Markup;

[assembly: AssemblyTitle("hype.sinhala")]
[assembly: AssemblyProduct("hype.sinhala")]
[assembly: AssemblyCompany("hype.sinhala contributors")]
[assembly: AssemblyDescription("Offline Sinhala Unicode and FM Legacy converter")]
[assembly: AssemblyCopyright("Copyright 2026 hype.sinhala contributors")]
[assembly: AssemblyVersion("1.1.0.0")]
[assembly: AssemblyFileVersion("1.1.0.0")]
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]
[assembly: ComVisible(false)]

namespace Hype.Sinhala
{
    internal static class Program
    {
        [STAThread]
        public static int Main()
        {
            try
            {
                var app = new Application();
                var editor = new EditorWindow();
                return app.Run(editor.Window);
            }
            catch (Exception e)
            {
                MessageBox.Show("The app could not continue.\n\n" + e.GetBaseException().Message,
                                "hype.sinhala", MessageBoxButton.OK, MessageBoxImage.Error);
                return 1;
            }
        }

        internal static object Resource(string file)
        {
            // Load only the XAML embedded at build time, never user-supplied markup.
            using (var stream=Assembly.GetExecutingAssembly().GetManifestResourceStream(file))
                return XamlReader.Load(stream);
        }
    }
}
