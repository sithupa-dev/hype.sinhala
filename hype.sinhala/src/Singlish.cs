using System;
using System.Text;

namespace Hype.Sinhala
{
    internal enum Layout { Phonetic, Wijesekara, English }

    // Both the interactive editor and bulk input use this transducer. Each key
    // consumes only the end of the current selection's left context. It never
    // respells a completed word or modifies text to the right of the caret.
    internal static class Singlish
    {
        private const char Hal='\u0DCA', Join='\u200D', Prefix='\u0F7A';
        private const string Lower = "අබකඩඑෆගහඉජකලමනඔපදරසටඋවවංයེ";
        private const string Upper = "ඇඹකඪඓෆඝඃඊඣකළමණඔඵදඍෂඨඋවවඞයེ";
        private const string WLower = "්ඉජාැෙටයසවනකපබදචුරිඑමඩඅංහ'";
        private const string WUpper = "ෟඊඣෘෑෆඨයෂළණඛඵභධඡූඍීඔඹඪඋඞශ\"";

        private static char Last(StringBuilder b, int skip=0)
        {
            return b.Length>skip ? b[b.Length-1-skip] : '\0';
        }

        private static bool IsBase(char ch)
        {
            return ch>='ක' && ch<='ෆ' && ch!='ඞ' && ch!='\u0DB2' && ch!='\u0DBC' && ch!='\u0DBE' && ch!='\u0DBF';
        }

        private static char Aspirate(char letter, char prior)
        {
            switch (letter)
            {
                case 'ක': return prior=='c'||prior=='C'?'ච':'ඛ';
                case 'ච': return 'ඡ';
                case 'ග': return 'ඝ';
                case 'ට': return 'ත';
                case 'ඨ': case 'ත': return 'ථ';
                case 'ඩ': return 'ද';
                case 'ද': return 'ධ';
                case 'ඬ': return 'ඳ';
                case 'ප': return 'ඵ';
                case 'බ': return 'භ';
                case 'ස': return 'ශ';
                case 'ෂ': return 'ෂ';
                default: return '\0';
            }
        }

        private static char Prefixed(char ch)
        {
            switch(ch)
            {
                case 'g': return 'ඟ';
                case 'j': return 'ඦ';
                case 'd': return 'ඬ';
                case 'k': case 'K': return 'ඤ';
                case 'h': return 'ඥ';
                case 'q': case 'Q': return 'ඳ';
                case 'n': return 'ං';
                default: return '\0';
            }
        }

        private static void Phonetic(StringBuilder b,char key,char prior)
        {
            if (!Legacy.IsLatin(key)) { b.Append(key); return; }
            char letter=key>='a'?Lower[key-'a']:Upper[key-'A'];
            if (Last(b)==Prefix)
            {
                b.Length--;
                char prefixed=Prefixed(key);
                if (prefixed!=0)
                {
                    b.Append(prefixed);
                    if (prefixed!='ං') b.Append(Hal);
                    return;
                }
            }
            char end=Last(b);
            if (letter==Prefix || letter=='ං' || letter=='ඃ' || letter=='ඞ')
            {
                b.Append(letter);
                return;
            }
            if (end==Hal)
            {
                if (letter=='හ')
                {
                    char strong=Aspirate(Last(b,1),prior);
                    if (strong!=0) { b[b.Length-2]=strong; return; }
                }
                if (letter=='ය'||letter=='ර') { b.Append(Join).Append(letter).Append(Hal); return; }
                if (letter=='උ' && Last(b,1)=='ර' && Last(b,2)==Join && Last(b,3)==Hal)
                {
                    // The web keyboard distinguishes "kru" (hal + vocalic r)
                    // from the single dependent sign typed with "kR".
                    b.Length-=3; b.Append('ෘ'); return;
                }
                if (letter=='අ') { b.Length--; return; }
                const string independent="ඇඉඋඍඑඔ";
                int vowel=independent.IndexOf(letter);
                if (vowel>=0) { b[b.Length-1]="ැිුෘෙො"[vowel]; return; }
            }
            else
            {
                char replacement='\0';
                switch (letter)
                {
                    case 'අ':
                        if (end=='අ') replacement='ආ';
                        else if (end=='ඇ') replacement='ඈ';
                        else if (end=='ැ') replacement='ෑ';
                        else if (IsBase(end)) { b.Append('ා'); return; }
                        break;
                    case 'ඇ':
                        if (end=='අ') replacement='ඇ';
                        else if (end=='ඇ') replacement='ඈ';
                        else if (end=='ැ') replacement='ෑ';
                        break;
                    case 'ඉ':
                        if (end=='ඉ') replacement='ඊ';
                        else if (end=='ි') replacement='ී';
                        else if (end=='අ') replacement='ඓ';
                        else if (IsBase(end)) { b.Append('ෛ'); return; }
                        break;
                    case 'උ':
                        if (end=='උ') replacement='ඌ';
                        else if (end=='ු') replacement='ූ';
                        else if (end=='ඍ') replacement='ඎ';
                        else if (end=='ෘ') replacement='ෲ';
                        else if (end=='අ'||end=='ඔ') replacement='ඖ';
                        else if (IsBase(end)) { b.Append('ෞ'); return; }
                        break;
                    case 'එ':
                        if (end=='එ') replacement='ඒ';
                        else if (end=='ෙ') replacement='ේ';
                        break;
                    case 'ඔ':
                        if (end=='ඔ') replacement='ඕ';
                        else if (end=='ො') replacement='ෝ';
                        break;
                }
                if (replacement!=0) { b[b.Length-1]=replacement; return; }
            }
            b.Append(letter);
            if (IsBase(letter)) b.Append(Hal);
        }

        private static void Wijesekara(StringBuilder b,char key)
        {
            char end=Last(b), symbol=key;
            string multi=null;
            if (key=='f')
            {
                if (end=='ෙ' && Last(b,1)=='\u200C') b[b.Length-1]='ෛ';
                else b.Append("\u200Cෙ");
                return;
            }
            if (key>='a' && key<='z') symbol=WLower[key-'a'];
            else if (key>='A' && key<='Z') symbol=WUpper[key-'A'];
            else
            {
                const string input="[]{};:'\",.<>";
                int at=input.IndexOf(key);
                if (at>=0) symbol="ඤ;ඥ:තථ.,ලගළඝ"[at];
            }
            switch(key)
            {
                case 'H': multi="්\u200Dය";break;
                case 'J': multi="ළු";break;
                case '\u0060': multi="්\u200Dර";break;
                case '\\': multi="්\u200D";break;
                case '~': return;
            }
            if (multi!=null)
            {
                if ((end=='ෙ' || end=='ෛ') && Last(b,1)!='\u200C')
                {
                    b.Length--; b.Append(multi).Append(end);
                }
                else b.Append(multi);
                return;
            }
            if (Last(b,1)=='\u200C' && (end=='ෙ' || end=='ෛ') && (IsBase(symbol)||symbol=='එ'||symbol=='ඞ'))
            {
                b.Length-=2;
                if (symbol=='එ' && end=='ෙ') b.Append('ඓ');
                else b.Append(symbol).Append(end);
                return;
            }
            char merged='\0';
            if (symbol==Hal)
            {
                if(end=='එ') merged='ඒ';
                else if(end=='ඔ') merged='ඕ';
                else if(end=='ෙ') merged='ේ';
                else if(end=='ො') merged='ෝ';
            }
            else if(symbol=='ෟ')
            {
                if(end=='උ') merged='ඌ';
                else if(end=='ඔ') merged='ඖ';
                else if(end=='ෙ') merged='ෞ';
            }
            else if (end=='අ')
            {
                if(symbol=='ා') merged='ආ';
                else if(symbol=='ැ') merged='ඇ';
                else if(symbol=='ෑ') merged='ඈ';
            }
            else if(end=='ෙ' && symbol=='ා') merged='ො';
            else if(end=='ඍ' && symbol=='ෘ') merged='ඎ';
            else if(end=='ෘ' && symbol=='ෘ') merged='ෲ';
            if (merged!=0) b[b.Length-1]=merged; else b.Append(symbol);
        }

        internal static void Key(StringBuilder b, char key, char prior, Layout layout)
        {
            if (layout==Layout.Phonetic) Phonetic(b,key,prior);
            else if (layout==Layout.Wijesekara) Wijesekara(b,key);
            else b.Append(key);
        }

        internal static string Type(string input, Layout layout=Layout.Phonetic)
        {
            if (String.IsNullOrEmpty(input)) return "";
            var text=new StringBuilder(input.Length);
            char prior='\0';
            bool brackets=layout==Layout.Phonetic;
            for (int i=0;i<input.Length;i++)
            {
                if (brackets && input[i]=='[' && i+1<input.Length && input[i+1]=='[')
                {
                    int end=input.IndexOf("]]",i+2,StringComparison.Ordinal);
                    if (end>=0)
                    {
                        text.Append(input,i+2,end-i-2);
                        i=end+1;
                        prior='\0';
                        continue;
                    }
                    brackets=false;
                }
                Key(text,input[i],prior,layout);
                prior=input[i];
            }
            return text.ToString();
        }
    }
}
