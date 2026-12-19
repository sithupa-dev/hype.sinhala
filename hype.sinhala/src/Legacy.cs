using System;
using System.Collections.Generic;
using System.Text;

namespace Hype.Sinhala
{
    // FM codes are printable characters, not bytes. Use ordinal matching. For example,
    // a smart quote, a plain quote and a combining vowel can mean very different things.
    internal sealed class Substitutions
    {
        private sealed class Node
        {
            internal Dictionary<char,Node> Next;
            internal string Value;
        }

        private readonly Node root = new Node();

        internal void Add(string key, string value, bool alias = false)
        {
            Node node = root;
            foreach (char c in key)
            {
                if (node.Next == null) node.Next = new Dictionary<char,Node>();
                Node child;
                if (!node.Next.TryGetValue(c, out child)) node.Next.Add(c, child = new Node());
                node = child;
            }
            if (node.Value != null && node.Value != value)
            {
                if (alias) return;
                throw new InvalidOperationException("Conflicting character map for " + key);
            }
            node.Value = value;
        }

        internal string Read(string text, ref int position)
        {
            Node node = root;
            int i = position;
            string best = null;
            while (i < text.Length && node.Next != null && node.Next.TryGetValue(text[i++], out node))
            {
                if (node.Value == null) continue;
                best = node.Value;
                position = i;
            }
            return best;
        }
    }

    internal sealed class Conversion
    {
        internal readonly string Text;
        internal readonly bool HasLatin;
        internal readonly bool HasUnmapped;
        internal Conversion(string text, bool latin = false, bool unmapped = false)
        {
            Text = text;
            HasLatin = latin;
            HasUnmapped = unmapped;
        }
    }

    internal static class Legacy
    {
        private static readonly Substitutions Encode = new Substitutions();
        private static readonly Substitutions Decode = new Substitutions();
        internal const string Consonants = "කඛගඝඞඟචඡජඣඤඥටඨඩඪණඬතථදධනඳපඵබභමඹයරලවශෂසහළෆ";
        internal const string Marks = "ාැෑිීුූෘෲෙේෛොෝෞ්";
        private const string Rak = "්\u200Dර", Yan = "්\u200Dය", Rep = "ර්\u200D";
        private static readonly Dictionary<string,string> Forms = new Dictionary<string,string>();

        static Legacy()
        {
            // Base letters correspond to the FM Abhaya keyboard positions. The few
            // letters with no reliable glyph are deliberately passed through instead.
            const string keys = "lL.>ÙÕpPc®[{gGvVK~;:oOk|mMnNuUhr,jYIiy<*";
            if (Consonants.Length != keys.Length) throw new InvalidOperationException("Incomplete keyboard");
            PairList("අ=w ආ=wd ඇ=we ඈ=wE ඉ=b ඊ=B උ=W ඌ=W! ඍ=R ඎ=RD ඏ=Ì ඐ=Ï එ=t ඒ=tA ඓ=ft ඔ=T ඕ=´ ඖ=T! ං=x ඃ=#");
            // Punctuation positions in the font. Use a real percent or full stop in Unicode.
            PairList(".=' ,=\" /=$ ?=@ !=æ (=^ )=& :=( ;=¦ %=] *=) +=¬ ×=« ‘=z ’=Z “=— ”=˜");
            Pair("=", "}");

            // Special glyphs replace an entire combination, including the base.
            // Each row is ordered short i, long i, al-lakuna. A dot uses the regular mark.
            foreach (string row in ("ඛÅÇÄ චÑÖÉ ඡýÂþ ජðÔÊ ටáàÜ ඨÀÁ. ඩäãâ ඪÎÐ. ණ‚Œ. ඬçéå " +
                                    "ථÓÒ. දÈ§. ධêëè ඳ¢£. ඵÝÚ. බìîí මñóï ඹôöò රßÍ¾ වúùõ").Split(' '))
                for (int j = 0; j < 3; ++j)
                    if (row[j+1] != '.') Forms.Add(row[0].ToString() + "ිී්"[j], row[j+1].ToString());
            foreach (string entry in "දුÿ දූ¥ ඳු÷ ඳූª රැ/ රෑ? රුre රූrE ලු¨ ලූÆ ළු¿ ළූ¿E ඤුû".Split(' '))
                Forms.Add(entry.Substring(0,2), entry.Substring(2));
            Forms.Add("ශ"+Rak+"ී","›");
            Forms.Add("රේ","fra");
            Encode.Add("ෘ","D");
            Encode.Add("ෲ","DD");
            Decode.Add("DD","ෲ");

            for (int n = 0; n < keys.Length; ++n)
            {
                string letter = Consonants[n].ToString(), key = keys[n].ToString();
                Syllables(letter, key);
                Syllables(letter + Rak, letter=="ද"?"ø":letter=="ර"?"r–":key+"%");
                Syllables(letter + Yan, letter=="ර"?"h–":key+"H");
                if (letter != "ය" && letter != "ර")
                {
                    Syllables(Rep + letter, key + "–");
                    Decode.Add(key+"_",Rep+letter,true);
                }
            }
            Syllables("ඦ","\u0060c");
            Syllables("ක්\u200Dෂ", "Ë");

            // Alternate key sequences found in existing documents are input only.
            foreach (string alias in new[] { "›=ශ්‍රී", "ø=ද්‍ර", "µ=ද්‍ය", "μ=ද්‍ය", "Š=ඬ",
                                              "‹=ඬි", "Ta=ඕ", "¿Q=ළූ", "ˉ=ඣි", "ta=ඒ", "f¾=රේ",
                                              "±=දැ", "ƒ=ඳැ", "¯=ඣි", "°=ඣී", "ü=ඤූ" })
            {
                string[] fields = alias.Split('=');
                Decode.Add(fields[0],fields[1],true);
            }
            foreach (string pair in new[] {"o%=ද්‍ර","r%=ර්‍ර","rH=ර්‍ය","µ=ද්‍ය","μ=ද්‍ය","Š=ඬ","X=ඞ"})
            {
                string[] fields = pair.Split('=');
                Decode.Add(fields[0],fields[1],true);
                foreach (char mark in Marks)
                    Decode.Add(Spell(fields[1],fields[0],mark,false),fields[1]+mark,true);
            }
            // Standalone marks are useful when pasting a fragment of an old document.
            const string raw = "deEsSqQDa!f%H";
            string[] unicode = {"ා","ැ","ෑ","ි","ී","ු","ූ","ෘ","්","ෞ","ෙ",Rak,Yan};
            for (int n=0; n<raw.Length; ++n) Decode.Add(raw[n].ToString(),unicode[n],true);
        }

        private static void Pair(string unicode, string legacy)
        {
            Encode.Add(unicode, legacy);
            Decode.Add(legacy, unicode);
        }

        private static void PairList(string entries)
        {
            foreach (string item in entries.Split(' '))
            {
                int p = item.IndexOf('=');
                Pair(item.Substring(0,p), item.Substring(p+1));
            }
        }

        private static void Syllables(string letter, string key)
        {
            Pair(letter, key);
            foreach (char mark in Marks)
            {
                string value = letter + mark;
                Pair(value, Spell(letter,key,mark,true));
                if (!(letter == "ර" && (mark == 'ැ' || mark == 'ෑ')))
                    Decode.Add(Spell(letter,key,mark,false),value,true);
                if (mark == 'ු' || mark == 'ූ')
                    Decode.Add(key + (mark == 'ු' ? "=" : "+"), value, true);
            }
        }

        private static string Spell(string letter, string key, char mark, bool useForms)
        {
            string special;
            if (useForms && Forms.TryGetValue(letter + mark,out special)) return special;
            // Kombuva precedes the written glyph in FM. The vowel belongs after the
            // entire cluster in Unicode, including rakaransaya or yansaya.
            switch (mark)
            {
                case 'ා': return key+"d";
                case 'ැ': return key+"e";
                case 'ෑ': return key+"E";
                case 'ි': return key+"s";
                case 'ී': return key+"S";
                case 'ු': return key+(useForms && "කගඟතභශ".Contains(letter) ? "=" : "q");
                case 'ූ': return key+(useForms && "කගඟතභශ".Contains(letter) ? "+" : "Q");
                case 'ෘ': return key+"D";
                case 'ෲ': return key+"DD";
                case 'ෙ': return "f"+key;
                case 'ේ': return "f"+Spell(letter,key,'්',useForms);
                case 'ෛ': return "ff"+key;
                case 'ො': return "f"+key+"d";
                case 'ෝ': return "f"+key+"da";
                case 'ෞ': return "f"+key+"!";
                case '්': return key+"a";
                default: throw new ArgumentOutOfRangeException("mark");
            }
        }

        internal static bool IsLatin(char c)
        {
            return (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
        }

        private static bool IsSinhala(char c) { return c >= '\u0D80' && c <= '\u0DFF'; }

        // Compose only Sinhala split vowel signs. Normalizing a whole mixed-language
        // document can change characters that belong to the user's original text.
        private static string JoinVowels(string source)
        {
            return source.Replace("ෝ","ෝ").Replace("ෝ","ෝ").Replace("ේ","ේ")
                         .Replace("ො","ො").Replace("ෞ","ෞ");
        }

        internal static Conversion Convert(string source, bool toLegacy, ISet<string> englishSpans = null)
        {
            if (toLegacy && englishSpans!=null) englishSpans.Clear();
            if (String.IsNullOrEmpty(source)) return new Conversion("");
            if (toLegacy)
            {
                bool any = false, letters = false;
                foreach (char c in source)
                {
                    if (IsSinhala(c)) { any = true; break; }
                    if (IsLatin(c)) letters = true;
                }
                if (!any) return new Conversion(source, letters);
                source = JoinVowels(source);
            }

            var result = new StringBuilder(source.Length);
            bool latin = false, unmapped = false, hasClosing = true;
            var table = toLegacy ? Encode : Decode;
            int i=0;
            while (i < source.Length)
            {
                char c = source[i];
                if (!toLegacy && c=='^' && englishSpans!=null && englishSpans.Count!=0)
                {
                    // Decode only spans we marked in this document. An arbitrary
                    // pair of parentheses in a pasted FM document can contain FM.
                    int end=i+1;
                    while (end<source.Length && !Char.IsWhiteSpace(source[end]) && source[end]!='^' && source[end]!='&') end++;
                    if (end<source.Length && source[end]=='&' && englishSpans.Contains(source.Substring(i+1,end-i-1)))
                    {
                        result.Append(source,i+1,end-i-1);
                        i=end+1;
                        continue;
                    }
                }
                if (!toLegacy && hasClosing && c=='[' && i+1<source.Length && source[i+1]=='[')
                {
                    int end = source.IndexOf("]]",i+2,StringComparison.Ordinal);
                    if (end >= 0)
                    {
                        result.Append(source,i+2,end-i-2);
                        i = end+2;
                        continue;
                    }
                    hasClosing = false;
                }
                if (toLegacy && !IsSinhala(c) && !Char.IsWhiteSpace(c) && c!='\u200D' && c!='\u200C')
                {
                    // Copy English tokens, URLs and e-mail addresses intact. Never
                    // send an already converted FM token through the mapper again.
                    int end=i;
                    bool english=false;
                    while (end<source.Length && !IsSinhala(source[end]) && !Char.IsWhiteSpace(source[end])
                           && source[end]!='\u200D' && source[end]!='\u200C')
                    {
                        english |= IsLatin(source[end]);
                        ++end;
                    }
                    if (english)
                    {
                        if (englishSpans!=null)
                        {
                            englishSpans.Add(source.Substring(i,end-i));
                            result.Append('^');
                        }
                        result.Append(source,i,end-i);
                        if (englishSpans!=null) result.Append('&');
                        latin=true; i=end; continue;
                    }
                    while (i<end)
                    {
                        string part=table.Read(source,ref i);
                        if (part==null) result.Append(source[i++]); else result.Append(part);
                    }
                    continue;
                }
                string converted = table.Read(source,ref i);
                if (converted != null) result.Append(converted);
                else
                {
                    if (toLegacy && (IsSinhala(c) || (c == '\u200D' && i>0 && IsSinhala(source[i-1]))))
                        unmapped = true;
                    result.Append(c);
                    i++;
                }
            }
            return new Conversion(result.ToString(),latin,unmapped);
        }
    }
}
