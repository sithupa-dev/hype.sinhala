using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Hype.Sinhala
{
    internal static class UiTests
    {
        private static Window window;
        private static int checks;
        private static string shots;
        private static T Get<T>(string key) where T : class { return (T)window.FindName(key); }
        private static void Click(string key)
        {
            Button button=Get<Button>(key);
            if (!button.IsEnabled) throw new Exception("Button disabled: "+key);
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent,button));
        }

        private static void Check(bool ok,string name)
        {
            ++checks;
            if (!ok) throw new Exception("UI test failed: "+name);
        }

        private static void TypeKeys(string text)
        {
            var box=Get<TextBox>("Source");
            foreach (char ch in text)
            {
                var composition=new TextComposition(InputManager.Current,box,ch.ToString());
                var args=new TextCompositionEventArgs(Keyboard.PrimaryDevice,composition) {
                    RoutedEvent=TextCompositionManager.PreviewTextInputEvent
                };
                box.RaiseEvent(args);
                if (!args.Handled) { box.SelectedText=ch.ToString(); box.CaretIndex=box.SelectionStart+box.SelectionLength; }
            }
        }
        private static void Draw(string name,int width=1100,int height=692)
        {
            var grid=Get<Grid>("Root");
            grid.Measure(new Size(width,height));
            grid.Arrange(new Rect(0,0,width,height));
            grid.UpdateLayout();
            Check(Math.Max(Get<TextBox>("Source").ActualHeight,Get<TextBox>("Result").ActualHeight)>80,"Editor height "+name);
            Check(Get<Button>("CopyText").ActualWidth>90,"Copy button "+name);
            if (shots==null) return;
            var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            bitmap.Render(grid);
            var encoder=new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var file=File.Create(Path.Combine(shots,name+".png"))) encoder.Save(file);
        }

        [STAThread]
        public static int Main(string[] args)
        {
            try { return Run(args); }
            catch (Exception e) { Console.Error.WriteLine(e); return 1; }
        }

        private static int Run(string[] args)
        {
            Console.OutputEncoding=new UTF8Encoding(false);
            if (args.Length!=0) { shots=args[0]; Directory.CreateDirectory(shots); }
            var app=new Application();
            app.ShutdownMode=ShutdownMode.OnExplicitShutdown;
            string clipboard="සිංහල";
            var editor=new EditorWindow(s=>clipboard=s,()=>clipboard);
            window=editor.Window;
            var input=Get<TextBox>("Source");
            var output=Get<TextBox>("Result");
            Check(!input.IsReadOnly && !Get<Button>("CopyText").IsEnabled,"Empty state");
            Check(editor.KeyboardInput.Mode==Layout.Phonetic,"Phonetic is default");
            Draw("empty"); Draw("compact",856,556);
            int keyCases=0;
            ConverterTests.PhoneticCases(delegate(string keys,string expected) {
                TypeKeys(keys);
                Check(input.Text==expected && input.CaretIndex==input.Text.Length,"typing "+keys+" expected "+expected+" got "+input.Text);
                keyCases++;
                input.Clear();
            });
            Console.WriteLine("{0} phonetic cases replayed through the editor.",keyCases);
            string[] states={"ස්","සි","සිං","සිංහ්","සිංහ","සිංහල්","සිංහල"};
            for (int i=0;i<states.Length;i++)
            {
                TypeKeys("sixhala"[i].ToString());
                Check(input.Text==states[i],"key step "+i+" got "+input.Text);
                Check(input.CaretIndex==input.Text.Length,"caret after step "+i);
            }
            Check(output.Text=="isxy,","Live FM");
            Click("CopyText"); Check(clipboard=="සිංහල","Copy active Unicode");
            Click("ConvertText");
            Check(Get<Grid>("ResultPanel").Visibility==Visibility.Visible && Get<Grid>("SourcePanel").Visibility==Visibility.Collapsed,"FM view");
            Check(clipboard=="isxy,","Convert copies the result");
            clipboard="";
            Click("CopyText"); Check(clipboard=="isxy,","Copy FM");
            Click("ConvertText"); Check(input.Text=="සිංහල" && clipboard=="සිංහල","Convert back and copy");
            foreach (string after in new[]{"සිංහ","සිං","සි","ස",""})
            {
                editor.KeyboardInput.Backspace();
                Check(input.Text==after,"Backspace "+after);
            }
            TypeKeys("x");
            Check(input.Text=="ං","Standalone x");
            Click("Clear"); input.Undo(); Check(input.Text=="ං","Undo clear");
            Click("Clear");
            TypeKeys("sihala"); input.CaretIndex=2; TypeKeys("x");
            Check(input.Text=="සිංහල" && input.CaretIndex==3,"Insert a mark at the caret");
            input.Select(0,3); TypeKeys("six"); Check(input.Text=="සිංහල","Replace selected text");
            Click("Clear");
            TypeKeys("k chaa dha dhha zga shrii laxkaa kA kAa kR");
            Check(input.Text=="ක් චා ද ධ ඟ ශ්‍රී ලංකා කැ කෑ කෘ","Typing clusters got "+input.Text);
            Click("Clear");
            TypeKeys("aayuboowan!");
            Check(input.Text=="ආයුබෝවන්!","Full word");
            Click("English"); TypeKeys(" ABC");
            Check(input.Text=="ආයුබෝවන්! ABC","English");
            Check(output.Text=="wdhqfndajkaæ ^ABC&","English markers");
            Click("LegacyTab"); Click("UnicodeTab");
            Check(input.Text=="ආයුබෝවන්! ABC","Tab switch preserves English");
            Click("Clear");
            Click("Wijesekara"); TypeKeys("isxy, Y\u0060S ,xld");
            Check(input.Text=="සිංහල ශ්‍රී ලංකා","Wijesekara "+input.Text);
            Click("Clear"); Click("Phonetic");
            clipboard="sixhala"; Click("Paste");
            Check(input.Text=="sixhala","Ordinary paste is literal");
            Click("Clear"); Click("PasteKeys");
            Check(input.Text=="සිංහල","Paste as keys");
            Click("Clear"); Click("LegacyTab"); clipboard="isxy,";
            Click("Paste"); Click("UnicodeTab"); Check(input.Text=="සිංහල","Decode pasted FM");
            Click("Clear"); Click("Example");
            Check(output.Text.StartsWith("wdhqfndajka"),"Example");
            Check(input.Text.Contains("ශ්‍රී ලංකාව හරිම ලස්සනයි."),"Example ending "+input.Text);
            Console.WriteLine("Preview: "+output.FontFamily.Source);
            Draw("keyboard");
            Click("LegacyTab"); Draw("legacy");
            Click("Split"); Draw("converter");
            bool toggleVisible=Get<Button>("Raw").Visibility==Visibility.Visible;
            string codes=output.Text;
            if (toggleVisible) Click("Raw");
            Check(output.Text==codes && output.FontFamily.Source=="Consolas","Raw FM view");
            Draw("codes");
            if (toggleVisible) Click("Raw");
            Click("Theme"); Draw("dark");
            Click("UnicodeTab"); Click("Split"); Click("Theme");
            Click("Bigger"); Check(input.FontSize==24,"Increase size");
            Click("Smaller"); Check(input.FontSize==22,"Decrease size");
            Click("Guide"); Check(Get<Grid>("HelpOverlay").Visibility==Visibility.Visible,"Guide");
            Draw("guide"); Click("GotIt");
            Check(Get<Grid>("MainContent").IsEnabled,"Dismiss guide");
            Click("Clear"); TypeKeys("sixhala");
            Draw("singlish");
            input.Text="කේක් ධර්මය ප්‍රේමය ප්‍රශ්න\r\nකැ කෑ කි කී කු කූ කො කෝ\r\nරැ රෑ රු රූ ලු ලූ දැ දෑ\r\nඋසස් අධ්‍යාපනය විශ්වවිද්‍යාලය\r\nශ්‍රී ලංකාවේ සුන්දරත්වය";
            Click("Split"); Draw("proof",1200,790);
            string scratch=Path.GetTempFileName();
            try
            {
                EditorWindow.SaveText(scratch,"ශ්‍රී ලංකා");
                editor.LoadFile(scratch);
                Check(input.Text=="ශ්‍රී ලංකා" && output.Text=="› ,xld","UTF-8 import");
                EditorWindow.SaveText(scratch,output.Text);
                Check(EditorWindow.ReadText(scratch,true)==output.Text,"UTF-8 export");
                File.WriteAllText(scratch,"úYajúoHd,h",Encoding.GetEncoding(1252));
                Check(EditorWindow.ReadText(scratch,true)=="úYajúoHd,h","Windows-1252 import");
            }
            finally { File.Delete(scratch); }
            window.Close();
            app.Shutdown();
            Console.WriteLine("{0} UI and file checks passed.",checks);
            return 0;
        }
    }
}
