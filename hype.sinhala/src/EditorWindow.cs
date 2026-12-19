using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Hype.Sinhala
{
    internal sealed class EditorWindow
    {
        internal readonly Window Window;
        private readonly TextBox source, result;
        private readonly PreviewFonts fonts = new PreviewFonts();
        private PreviewFont previousFm;
        private readonly DispatcherTimer noticeTimer = new DispatcherTimer();
        private readonly DispatcherTimer updateTimer = new DispatcherTimer();
        private readonly Action<string> writeClipboard;
        private readonly Func<string> readClipboard;
        private bool fm, split, dark, changing, pendingFm;
        private int size=22;
        private Conversion last=new Conversion("");
        internal readonly KeyboardEditor KeyboardInput;
        private TextBox Active { get { return fm ? result : source; } }
        private readonly HashSet<string> englishSpans=new HashSet<string>(StringComparer.Ordinal);

        private T Find<T>(string id) where T:class { return (T)Window.FindName(id); }
        private Button Btn(string id) { return Find<Button>(id); }
        private TextBlock Label(string id) { return Find<TextBlock>(id); }
        private void Icon(string id,string key)
        {
            Find<System.Windows.Shapes.Path>(id).Data=(Geometry)Window.FindResource(key);
        }
        private void On(string name,Action a) { Btn(name).Click+=delegate { a(); }; }
        private void ColorOf(FrameworkElement item,DependencyProperty property,string key)
        {
            item.SetResourceReference(property,key);
        }

        internal EditorWindow() : this(Clipboard.SetText, Clipboard.GetText) { }
        internal EditorWindow(Action<string> copy, Func<string> paste)
        {
            writeClipboard=copy; readClipboard=paste;
            Window=(Window)Program.Resource("Window.xaml");
            source=Find<TextBox>("Source"); result=Find<TextBox>("Result");
            Find<ContentControl>("Brand").Content=Program.Resource("Mark.xaml");
            Find<ContentControl>("Artwork").Content=Program.Resource("EmptyState.xaml");
            Label("VersionText").Text="hype.sinhala   /   v"+Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
            WindowChrome.SetWindowChrome(Window,new WindowChrome {
                CaptionHeight=0,CornerRadius=new CornerRadius(0),GlassFrameThickness=new Thickness(0),
                UseAeroCaptionButtons=false,ResizeBorderThickness=new Thickness(6)
            });
            Window.MaxHeight=Double.PositiveInfinity;
            Rect work=SystemParameters.WorkArea;
            if (work.Width<Window.Width) Window.Width=Math.Max(Window.MinWidth,work.Width-24);
            if (work.Height<Window.Height) Window.Height=Math.Max(Window.MinHeight,work.Height-24);
            Window.Loaded+=delegate { source.Focus(); };
            Find<Grid>("TitleBar").MouseLeftButtonDown+=DragTitle;
            Window.StateChanged+=delegate {
                bool max=Window.WindowState==WindowState.Maximized;
                Icon("MaxIcon",max?"Restore":"Maximize");
                Btn("Max").ToolTip=max?"Restore":"Maximize";
                Find<Grid>("Root").Margin=max?new Thickness(SystemParameters.WindowResizeBorderThickness.Left+4):new Thickness(0);
            };
            On("Min",delegate {Window.WindowState=WindowState.Minimized;});
            On("Max",ToggleMaximize);
            On("Exit",Window.Close);
            On("Theme",ToggleTheme);
            On("Guide",delegate {Help(true);});
            On("GotIt",delegate {Help(false);});
            On("CloseGuide",delegate {Help(false);});
            Find<Grid>("HelpOverlay").MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e) {
                if (e.OriginalSource==sender) Help(false);
            };
            KeyboardInput=new KeyboardEditor(source);
            On("Phonetic",delegate { SetLayout(Layout.Phonetic); });
            On("Wijesekara",delegate { SetLayout(Layout.Wijesekara); });
            On("English",delegate { SetLayout(Layout.English); });
            On("UnicodeTab",delegate { SetActive(false,true); });
            On("LegacyTab",delegate { SetActive(true,true); });
            On("ConvertText",Swap);
            On("Split",ToggleSplit);
            On("Bigger",delegate { ResizeText(2); Active.Focus(); });
            On("Smaller",delegate { ResizeText(-2); Active.Focus(); });
            On("UnicodeFace",delegate { ChooseFont(true); });
            On("LegacyFace",delegate { ChooseFont(false); });
            On("Raw",ToggleCodes);
            On("Open",OpenFile); On("Save",SaveFile);
            On("Clear",delegate { ReplaceInput(""); });
            On("Paste",delegate { Paste(false); });
            On("PasteKeys",delegate { Paste(true); });
            On("CopyText",Copy); On("Example",Example);
            noticeTimer.Interval=TimeSpan.FromSeconds(2.6);
            noticeTimer.Tick+=delegate { ResetNotice(); };
            updateTimer.Interval=TimeSpan.FromMilliseconds(125);
            updateTimer.Tick+=delegate { ConvertNow(); };
            source.TextChanged+=delegate { Edited(false); };
            result.TextChanged+=delegate { Edited(true); };
            source.GotKeyboardFocus+=delegate { if (fm) SetActive(false,false); };
            result.GotKeyboardFocus+=delegate { if (!fm) SetActive(true,false); };
            Window.PreviewKeyDown+=Shortcut;
            Window.AllowDrop=true;
            Window.PreviewDragOver+=delegate(object sender,DragEventArgs e) {
                if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
                e.Effects=Find<Grid>("MainContent").IsEnabled?DragDropEffects.Copy:DragDropEffects.None;
                e.Handled=true;
            };
            Window.PreviewDrop+=delegate(object sender,DragEventArgs e) {
                if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
                e.Handled=true;
                if (!Find<Grid>("MainContent").IsEnabled) return;
                var paths=e.Data.GetData(DataFormats.FileDrop) as string[];
                if (paths!=null && paths.Length==1 && String.Equals(Path.GetExtension(paths[0]),".txt",StringComparison.OrdinalIgnoreCase))
                    LoadFile(paths[0]);
                else Notify("Drop one .txt file here.",true);
            };
            CreateGuide();
            ResizeText(0);
            RefreshView();
        }

        private void DragTitle(object sender,MouseButtonEventArgs e)
        {
            // Button clicks are handled by their controls before this bubbling event.
            if (e.ClickCount==2) { ToggleMaximize(); return; }
            if (e.LeftButton==MouseButtonState.Pressed)
            {
                if (Window.WindowState==WindowState.Maximized)
                {
                    var p=e.GetPosition(Window);
                    double relative=p.X/Window.ActualWidth;
                    Window.WindowState=WindowState.Normal;
                    Window.Left+=p.X-Window.RestoreBounds.Width*relative;
                    Window.Top=SystemParameters.WorkArea.Top;
                }
                Window.DragMove();
            }
        }
        private void ToggleMaximize()
        {
            Window.WindowState=Window.WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized;
        }

        private void ToggleTheme()
        {
            dark=!dark;
            string[] keys="Paper Surface Ink Muted Dim Line Faint Tray Accent Primary Tint Teal Mint Focus Alert".Split(' ');
            string[] palette=(dark
                ?"15151F 20202E F2F1FC B7B6CE A19FBA 3B3B50 2A2A3D 27273A B6A4FF 7255EF 342D51 75E7C8 183D3B A291FF FFC484"
                :"F5F6FB FFFFFF 202034 62667F 83879F E1E3EE F4F5F9 E8EAF3 6245DE 6447E5 EFEBFF 097E69 DCFAF1 917DF5 995209").Split(' ');
            for (int i=0; i<keys.Length; ++i)
            {
                var brush=new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+palette[i]));
                brush.Freeze();
                Window.Resources[keys[i]]=brush;
            }
            Icon("ThemeIcon",dark?"Sun":"Moon");
            Btn("Theme").ToolTip=dark?"Light theme":"Dark theme";
        }

        private void Help(bool show)
        {
            Find<Grid>("HelpOverlay").Visibility=show?Visibility.Visible:Visibility.Collapsed;
            Find<Grid>("MainContent").IsEnabled=!show;
            if (show)
            {
                Find<ScrollViewer>("HelpScroll").ScrollToTop();
                Btn("CloseGuide").Focus();
            }
            else Active.Focus();
        }

        private void SetLayout(Layout value)
        {
            KeyboardInput.Mode=value;
            SetActive(false,true);
        }

        private void SetActive(bool legacy, bool focus)
        {
            if (updateTimer.IsEnabled) ConvertNow();
            fm=legacy;
            RefreshView();
            if(focus) Active.Focus();
        }

        private void Swap()
        {
            SetActive(!fm,true);
            if (Active.Text.Length!=0) Copy();
        }
        private void ToggleSplit() { split=!split; SetActive(fm,true); }

        private static Visibility Show(bool flag)
        {
            return flag?Visibility.Visible:Visibility.Collapsed;
        }

        private void Highlight(string name, bool active, bool strong=false)
        {
            var button=Btn(name);
            if (strong && active) button.Foreground=Brushes.White;
            else ColorOf(button,Control.ForegroundProperty,active?"Accent":"Muted");
            ColorOf(button,Control.BackgroundProperty,active?(strong?"Primary":"Surface"):(strong?"Surface":"Tray"));
        }

        private void RefreshView()
        {
            var layout=KeyboardInput.Mode;
            Highlight("Phonetic",layout==Layout.Phonetic && !fm);
            Highlight("Wijesekara",layout==Layout.Wijesekara && !fm);
            Highlight("English",layout==Layout.English && !fm);
            Highlight("UnicodeTab",!fm,true);
            Highlight("LegacyTab",fm,true);
            ColorOf(Btn("Split"),Control.BackgroundProperty,split?"Tint":"Surface");
            ColorOf(Btn("Split"),Control.ForegroundProperty,split?"Accent":"Ink");
            ColorOf(Btn("Split"),Control.BorderBrushProperty,split?"Focus":"Line");
            Grid left=Find<Grid>("SourcePanel"),right=Find<Grid>("ResultPanel");
            left.Visibility=Show(split || !fm);
            right.Visibility=Show(split || fm);
            Grid.SetColumnSpan(left,split?1:3);
            Grid.SetColumnSpan(right,split?1:3);
            Grid.SetColumn(right,split?2:0);
            Find<Border>("Divider").Visibility=Show(split);
            Label("SiCaption").Visibility=Label("FmCaption").Visibility=Show(split);
            ColorOf(Label("SiCaption"),TextBlock.ForegroundProperty,!fm?"Accent":"Muted");
            ColorOf(Label("FmCaption"),TextBlock.ForegroundProperty,fm?"Accent":"Muted");
            Find<ContentControl>("Artwork").Visibility=Show(!split);
            Btn("UnicodeFace").Visibility=Show(split || !fm);
            Btn("LegacyFace").Visibility=Show(split || fm);
            Btn("Raw").Visibility=Show((split || fm) && fonts.Legacy.Count>1);
            Btn("PasteKeys").Visibility=Show(!fm);
            Label("ConvertLabel").Text=fm?"To Unicode":"Convert";
            Label("Placeholder").Text=layout==Layout.English?"Type in English…":"සිංහලෙන් ලියන්න…";
            Label("PlaceholderHint").Text=layout==Layout.Phonetic?"Type sixhala for සිංහල. Press x for ං.":
                layout==Layout.Wijesekara?"Type isxy, for සිංහල.":"Switch to Phonetic to continue in Sinhala.";
            SetHints();
            UpdateState();
        }

        private void SetHints()
        {
            StackPanel row=Find<StackPanel>("Hints");
            row.Children.Clear();
            if (fm || KeyboardInput.Mode==Layout.English)
            {
                var note=new TextBlock { Text=fm?"FM Legacy   ·   "+fonts.Fm.Label:"English   ·   Direct input",FontSize=13,
                    VerticalAlignment=VerticalAlignment.Center };
                ColorOf(note,TextBlock.ForegroundProperty,"Muted");
                row.Children.Add(note);
                return;
            }
            string entries=KeyboardInput.Mode==Layout.Phonetic ?
                "x:ං H:ඃ A:ඇ aa:ආ da:ඩ dha:ද zga:ඟ" : "x:ං w:අ wd:ආ l:ක fl:කෙ fld:කො";
            foreach (string pair in entries.Split(' '))
            {
                string[] fields=pair.Split(':');
                var badge=new Border { Padding=new Thickness(7,2,7,3),CornerRadius=new CornerRadius(5),
                    VerticalAlignment=VerticalAlignment.Center };
                ColorOf(badge,Border.BackgroundProperty,"Tint");
                var key=new TextBlock { Text=fields[0],FontFamily=new FontFamily("Consolas"),
                    FontSize=13,FontWeight=FontWeights.SemiBold };
                ColorOf(key,TextBlock.ForegroundProperty,"Accent");
                badge.Child=key;
                row.Children.Add(badge);
                var value=new TextBlock { Text=fields[1], FontFamily=new FontFamily("Nirmala UI"),
                    FontSize=16, Margin=new Thickness(6,0,16,1),VerticalAlignment=VerticalAlignment.Center };
                ColorOf(value,TextBlock.ForegroundProperty,"Muted");
                row.Children.Add(value);
            }
        }

        private void CreateGuide()
        {
            GuideSection("Vowels","a අ|aa ආ|A ඇ|Aa ඈ|i ඉ|ii ඊ|u උ|uu ඌ|R ඍ|Ru ඎ|e එ|ee ඒ|ai ඓ|o ඔ|oo ඕ|au ඖ");
            GuideSection("Consonants","ka ක|kha ඛ|ga ග|gha ඝ|X ඞ|zga ඟ|cha ච|chha ඡ|ja ජ|Ja ඣ|zka ඤ|zha ඥ|zja ඦ|ta ට|Ta ඨ|da ඩ|Da ඪ|Na ණ|zda ඬ|tha ත|thha ථ|dha ද|qa ද|dhha ධ|na න|zdha ඳ|zqa ඳ|pa ප|pha ඵ|ba බ|bha භ|ma ම|Ba ඹ|ya ය|ra ර|la ල|wa ව|va ව|sha ශ|Sa ෂ|sa ස|ha හ|La ළ|fa ෆ");
            GuideSection("Signs and combinations","x ං|zn ං|H ඃ|k ක්|ka ක|kaa කා|kA කැ|kAa කෑ|ki කි|kii කී|ku කු|kuu කූ|kR කෘ|kRu කෲ|ke කෙ|kee කේ|kai කෛ|ko කො|koo කෝ|kau කෞ|kra ක්‍ර|kri ක්‍රි|kya ක්‍ය|shrii ශ්‍රී");
            GuideSection("Wijesekara examples","w අ|wd ආ|we ඇ|l ක|la ක්|fl කෙ|fla කේ|fld කො|flda කෝ|l\u0060 ක්‍ර|lH ක්‍ය|Y\u0060S ශ්‍රී");
        }

        private void GuideSection(string heading,string values)
        {
            var table=Find<StackPanel>("KeyTable");
            var title=new TextBlock { Text=heading,FontWeight=FontWeights.SemiBold,FontSize=16,Margin=new Thickness(0,14,0,7) };
            ColorOf(title,TextBlock.ForegroundProperty,"Accent"); table.Children.Add(title);
            var grid=new UniformGrid { Columns=6 };
            foreach(string pair in values.Split('|'))
            {
                string[] item=pair.Split(' ');
                var tile=new Border { CornerRadius=new CornerRadius(6),Margin=new Thickness(0,0,5,5),Padding=new Thickness(8,3,8,4) };
                ColorOf(tile,Border.BackgroundProperty,"Faint");
                var body=new Grid();
                var keys=new TextBlock { Text=item[0],FontSize=13, FontFamily=new FontFamily("Consolas"),VerticalAlignment=VerticalAlignment.Center };
                ColorOf(keys,TextBlock.ForegroundProperty,"Muted");
                var glyph=new TextBlock { Text=item[1],FontSize=16, FontFamily=new FontFamily("Nirmala UI"), HorizontalAlignment=HorizontalAlignment.Right };
                body.Children.Add(keys); body.Children.Add(glyph); tile.Child=body;
                grid.Children.Add(tile);
            }
            table.Children.Add(grid);
        }

        private void ReplaceInput(string value)
        {
            TextBox box=Active;
            box.Focus();
            box.SelectAll();
            box.SelectedText=value;
            box.CaretIndex=box.Text.Length;
            box.ScrollToHome();
            if (updateTimer.IsEnabled) ConvertNow();
        }

        private void ResizeText(int by)
        {
            size=Math.Min(48,Math.Max(14,size+by));
            Label("SizeText").Text=size.ToString(CultureInfo.InvariantCulture);
            Btn("Smaller").IsEnabled=size>14;
            Btn("Bigger").IsEnabled=size<48;
            PreviewFonts.Apply(source,fonts.Si,false,size);
            PreviewFonts.Apply(result,fonts.Fm,true,size);
            Label("SiName").Text=fonts.Si.Label;
            Label("FmName").Text=fonts.Fm.Label;
            Btn("Raw").ToolTip=fonts.Fm.Raw?"Show the FM font preview":"Show raw FM codes";
            ColorOf(Btn("Raw"),Control.ForegroundProperty,fonts.Fm.Raw?"Accent":"Muted");
            ColorOf(Btn("Raw"),Control.BackgroundProperty,fonts.Fm.Raw?"Tint":"Surface");
        }

        private void ToggleCodes()
        {
            if (fonts.Legacy.Count==1) return;
            if (fonts.Fm.Raw) fonts.Fm=previousFm??fonts.Legacy[0];
            else
            {
                previousFm=fonts.Fm;
                fonts.Fm=fonts.Legacy[fonts.Legacy.Count-1];
            }
            ResizeText(0);
            ResetNotice();
        }

        private void ChooseFont(bool input)
        {
            bool legacy=!input;
            var current=legacy?fonts.Fm:fonts.Si;
            var target=Btn(input?"UnicodeFace":"LegacyFace");
            var menu=new ContextMenu { PlacementTarget=target, Placement=PlacementMode.Bottom,
                MaxHeight=320, MinWidth=188, FontSize=14 };
            foreach (var font in legacy?fonts.Legacy:fonts.Unicode)
            {
                PreviewFont face=font;
                var item=new MenuItem { Header=face.Label, IsChecked=face==current,
                    ToolTip=face.Raw?"Show the exact characters that will be copied":face.Name,
                    Padding=new Thickness(7,5,13,5) };
                item.Click+=delegate {
                    if (legacy)
                    {
                        if (!fonts.Fm.Raw) previousFm=fonts.Fm;
                        fonts.Fm=face;
                    }
                    else fonts.Si=face;
                    ResizeText(0); ResetNotice();
                };
                menu.Items.Add(item);
            }
            if (legacy && fonts.Legacy.Count==1)
                menu.Items.Add(new MenuItem { Header="No FM font installed",IsEnabled=false });
            menu.IsOpen=true;
        }

        private static string Count(string text)
        {
            int words=0, chars=0;
            bool inWord=false;
            for (int i=0;i<text.Length;i++)
            {
                char c=text[i];
                bool space=Char.IsWhiteSpace(c);
                if (!space && !inWord) words++;
                inWord=!space;
                if (c=='\r' && i+1<text.Length && text[i+1]=='\n') continue;
                if (Char.IsLowSurrogate(c) && i!=0 && Char.IsHighSurrogate(text[i-1])) continue;
                chars++;
            }
            return String.Format(CultureInfo.CurrentCulture,"{0:N0} {1}   ·   {2:N0} {3}", words,words==1?"word":"words",chars,chars==1?"character":"characters");
        }

        private void Edited(bool fromFm)
        {
            if (changing) return;
            if (updateTimer.IsEnabled && pendingFm!=fromFm) updateTimer.Stop();
            pendingFm=fromFm;
            if ((fromFm?result:source).Text.Length<12000) ConvertNow();
            else
            {
                updateTimer.Stop(); updateTimer.Start();
                Message("Converting…",false);
            }
        }

        private void ConvertNow()
        {
            updateTimer.Stop();
            TextBox input=pendingFm?result:source, other=pendingFm?source:result;
            last=Legacy.Convert(input.Text,!pendingFm,englishSpans);
            // Only actual edits regenerate the other buffer. Merely switching
            // tabs preserves the original spelling, cursor and undo history.
            if (last.Text!=other.Text)
            {
                changing=true;
                try
                {
                    int caret=other.CaretIndex;
                    other.IsUndoEnabled=false;
                    other.Text=last.Text;
                    other.CaretIndex=Math.Min(caret,other.Text.Length);
                    if (caret==0) other.ScrollToHome();
                }
                finally { other.IsUndoEnabled=true; changing=false; }
            }
            UpdateState();
        }

        private void UpdateState()
        {
            Find<Grid>("InputEmpty").Visibility=Show(source.Text.Length==0);
            Label("OutputEmpty").Visibility=Show(result.Text.Length==0);
            bool any=Active.Text.Length>0;
            Btn("Clear").IsEnabled=Btn("Save").IsEnabled=Btn("CopyText").IsEnabled=any;
            Label("Count").Text=Count(Active.Text);
            ResetNotice();
        }

        private void Example()
        {
            SetActive(false,true);
            const string demo="aayuboowan!\r\n\r\nmama sixhala liyanawaa.\r\nshrii laxkaawa harima lassanayi.";
            ReplaceInput(KeyboardInput.Mode==Layout.English ? "Hello, Sri Lanka!" : Singlish.Type(demo));
        }

        private void Message(string message,bool warning)
        {
            ColorOf(Label("Status"),TextBlock.ForegroundProperty,warning?"Alert":"Muted");
            ColorOf(Find<System.Windows.Shapes.Path>("StatusIcon"),System.Windows.Shapes.Shape.StrokeProperty,warning?"Alert":"Muted");
            Label("Status").Text=message;
        }

        private void ResetNotice()
        {
            noticeTimer.Stop();
            Icon("CopyIcon","Copy"); Label("CopyLabel").Text="Copy text";
            if (last.HasUnmapped) Message("Some symbols have no FM equivalent. They are still in Unicode.",true);
            else if (fm && (last.HasLatin || englishSpans.Count!=0))
                Message("Use an English font for bracketed words after pasting and remove the brackets.",true);
            else if (fm) Message("After pasting, choose "+(fonts.Fm.Raw?"FM Abhaya or a compatible FM font":fonts.Fm.Label)+" in your document.",false);
            else if (KeyboardInput.Mode==Layout.English) Message("English text stays as typed. Ctrl+1 returns to Phonetic.",false);
            else if (KeyboardInput.Mode==Layout.Wijesekara) Message("Type isxy, for සිංහල. Press F1 for the key guide.",false);
            else Message("Type sixhala for සිංහල or shrii laxkaa for ශ්‍රී ලංකා. Press F1 for all keys.",false);
        }

        private void Notify(string message,bool warning)
        {
            noticeTimer.Stop(); Message(message,warning); noticeTimer.Start();
        }

        private void Copy()
        {
            if (updateTimer.IsEnabled) ConvertNow();
            if (Active.Text.Length==0) return;
            try
            {
                writeClipboard(Active.Text);
                Icon("CopyIcon","Done"); Label("CopyLabel").Text="Copied";
                Notify(fm?"Copied FM text. Apply an FM font after pasting.":"Unicode text copied to the clipboard.",false);
            }
            catch (ExternalException) { Notify("Clipboard is busy. Please try copying again.",true); }
        }

        private void Paste(bool asKeys)
        {
            try
            {
                string value=readClipboard();
                if (String.IsNullOrEmpty(value)) { Notify("The clipboard has no text to paste.",false); return; }
                if (asKeys)
                {
                    SetActive(false,true);
                    value=Singlish.Type(value);
                }
                TextBox box=Active;
                box.Focus();
                int start=box.SelectionStart, oldLength=box.Text.Length-box.SelectionLength;
                box.SelectedText=value;
                box.CaretIndex=Math.Min(box.Text.Length,start+box.Text.Length-oldLength);
                int line=box.GetLineIndexFromCharacterIndex(box.CaretIndex);
                if(line>=0) box.ScrollToLine(line);
            }
            catch (ExternalException) { Notify("Clipboard is busy. Please try pasting again.",true); }
        }

        private void OpenFile()
        {
            var dialog=new OpenFileDialog { Title="Open text",Filter="Text files (*.txt)|*.txt",DefaultExt=".txt",
                CheckFileExists=true, Multiselect=false };
            if (dialog.ShowDialog(Window)==true) LoadFile(dialog.FileName);
        }

        internal static string ReadText(string path,bool oldFm)
        {
            try
            {
                using (var stream=new StreamReader(path,new UTF8Encoding(false,true),true))
                    return stream.ReadToEnd();
            }
            catch (DecoderFallbackException)
            {
                if (!oldFm) throw;
                return File.ReadAllText(path,Encoding.GetEncoding(1252));
            }
        }

        internal void LoadFile(string path)
        {
            try
            {
                string text=ReadText(path,fm);
                if (text.IndexOf('\0')>=0) { Notify("Choose a plain-text file saved as UTF-8 or with a Unicode byte order mark.",true); return; }
                ReplaceInput(text);
                if (!last.HasUnmapped && !last.HasLatin) Notify("File opened. Press Ctrl+Z to restore your previous input.",false);
            }
            catch (DecoderFallbackException) { Notify("Open UTF-8 text, or switch to FM input for a Windows-1252 file.",true); }
            catch (IOException) { Notify("Could not read that file. Check whether it is in use.",true); }
            catch (UnauthorizedAccessException) { Notify("Windows could not open the file with your current permissions.",true); }
        }

        internal static void SaveText(string path,string value)
        {
            File.WriteAllText(path,value,new UTF8Encoding(true));
        }

        private void SaveFile()
        {
            if (updateTimer.IsEnabled) ConvertNow();
            if (Active.Text.Length==0) return;
            var dialog=new SaveFileDialog { Title="Save active text",Filter="Text files (*.txt)|*.txt",
                DefaultExt=".txt",AddExtension=true,OverwritePrompt=true,FileName=fm?"sinhala-fm.txt":"sinhala-unicode.txt" };
            if (dialog.ShowDialog(Window)!=true) return;
            try
            {
                SaveText(dialog.FileName,Active.Text);
                Notify("Text saved as UTF-8.",false);
            }
            catch (IOException) { Notify("Could not save the file. Try a different name or folder.",true); }
            catch (UnauthorizedAccessException) { Notify("Windows did not allow writing there. Try a different folder.",true); }
        }

        private void Shortcut(object sender,KeyEventArgs e)
        {
            if (Find<Grid>("HelpOverlay").Visibility==Visibility.Visible)
            {
                if (e.Key==Key.Escape || e.Key==Key.F1) { Help(false); e.Handled=true; }
                return;
            }
            if (e.Key==Key.F1) { Help(true); e.Handled=true; return; }
            if (Keyboard.Modifiers==(ModifierKeys.Control|ModifierKeys.Shift) && e.Key==Key.V)
            {
                e.Handled=true; Paste(true); return;
            }
            if (Keyboard.Modifiers!=ModifierKeys.Control) return;
            e.Handled=true;
            switch (e.Key)
            {
                case Key.D1: SetLayout(Layout.Phonetic); break;
                case Key.D2: SetLayout(Layout.Wijesekara); break;
                case Key.D3: SetLayout(Layout.English); break;
                case Key.B: ToggleSplit(); break;
                case Key.R: Swap(); break;
                case Key.O: OpenFile(); break;
                case Key.S: SaveFile(); break;
                case Key.L: ReplaceInput(""); break;
                case Key.Enter: Copy(); break;
                case Key.OemPlus: case Key.Add: ResizeText(2); break;
                case Key.OemMinus: case Key.Subtract: ResizeText(-2); break;
                case Key.D0: ResizeText(22-size); break;
                case Key.V:
                    if (!Active.IsKeyboardFocused) Paste(false); else e.Handled=false;
                    break;
                default: e.Handled=false; break;
            }
        }
    }
}
