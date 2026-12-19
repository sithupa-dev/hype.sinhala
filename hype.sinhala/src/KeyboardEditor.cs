using System;
using System.Text;
using System.Windows.Controls;
using System.Windows.Input;

namespace Hype.Sinhala
{
    // Attach to this editor only. No system hooks, global keyboard changes or
    // clipboard polling. Paste, undo, selection, navigation and IME input remain native.
    internal sealed class KeyboardEditor
    {
        private readonly TextBox box;
        private char prior;
        private int expectedCaret=-1;
        private Layout layout;

        internal KeyboardEditor(TextBox target)
        {
            box=target;
            box.PreviewTextInput+=Typing;
            box.PreviewKeyDown+=Deleting;
            box.LostKeyboardFocus+=delegate { Reset(); };
            box.TextChanged+=delegate { Reset(); };
            box.SelectionChanged+=delegate { Reset(); };
        }

        internal Layout Mode
        {
            get { return layout; }
            set { layout=value; Reset(); }
        }

        private void Reset() { prior='\0'; expectedCaret=-1; }

        private void Typing(object sender,TextCompositionEventArgs e)
        {
            if (layout==Layout.English || String.IsNullOrEmpty(e.Text) ||
                (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows))!=0) return;
            foreach(char c in e.Text)
                if (c<32 || c>126) return;
            if (e.Text.Length==1 && !Legacy.IsLatin(e.Text[0]) && layout==Layout.Phonetic) return;
            e.Handled=true;
            InsertKeys(e.Text);
        }

        internal void InsertKeys(string keys)
        {
            if (String.IsNullOrEmpty(keys)) return;
            int at=box.SelectionStart;
            string text=box.Text;
            int start=Math.Max(0,at-6);
            if (start>0 && start<text.Length && Char.IsLowSurrogate(text[start])) --start;
            string original=text.Substring(start,at-start);
            var buffer=new StringBuilder(original);
            char prev=(at==expectedCaret && box.SelectionLength==0)?prior:'\0';
            foreach (char key in keys)
            {
                Singlish.Key(buffer,key,prev,layout);
                prev=key;
            }
            // Touch only the portion that changed, preserving undo and the suffix.
            int same=0;
            while(same<original.Length && same<buffer.Length && original[same]==buffer[same]) same++;
            Replace(start+same,at-start-same+box.SelectionLength,buffer.ToString(same,buffer.Length-same));
            prior=prev;
            expectedCaret=box.CaretIndex;
        }

        private void Deleting(object sender,KeyEventArgs e)
        {
            if (layout==Layout.English || Keyboard.Modifiers!=ModifierKeys.None || e.Key!=Key.Back) return;
            if (box.SelectionLength!=0 || box.SelectionStart==0) return;
            // The phonetic keyboard removes the last Sinhala code point. WPF's
            // default Backspace can remove an entire cluster, including its base.
            char last=box.Text[box.SelectionStart-1];
            if ((last>='\u0D80' && last<='\u0DFF') || last=='\u200D' || last=='\u200C' || last=='\u0F7A')
            {
                e.Handled=true;
                Backspace();
            }
        }

        internal void Backspace()
        {
            int at=box.SelectionStart;
            if (box.SelectionLength>0) { Replace(at,box.SelectionLength,""); return; }
            if (at==0) return;
            int n=1;
            string text=box.Text;
            if (at>=2 && (Char.IsSurrogatePair(text,at-2) || (text[at-2]=='\r' && text[at-1]=='\n'))) n=2;
            Replace(at-n,n,"");
        }

        private void Replace(int start,int count,string replacement)
        {
            if(count==0 && replacement.Length==0) return;
            string text=box.Text;
            int end=start+count;
            box.BeginChange();
            try
            {
                // TextBox.Select snaps positions in a Sinhala cluster to a valid
                // caret stop. Expand to that cluster and restore its untouched
                // edges, so replacing the hal in ස් changes the glyph to සි.
                int left=start, right=end;
                box.Select(left,right-left);
                while (box.SelectionStart>start && left>0)
                {
                    --left;
                    box.Select(left,right-left);
                }
                while (box.SelectionStart+box.SelectionLength<end && right<text.Length)
                {
                    ++right;
                    box.Select(left,right-left);
                }
                left=box.SelectionStart;
                right=left+box.SelectionLength;
                box.SelectedText=text.Substring(left,start-left)+replacement+text.Substring(end,right-end);
                box.Select(start+replacement.Length,0);
            }
            finally { box.EndChange(); }
        }
    }
}
