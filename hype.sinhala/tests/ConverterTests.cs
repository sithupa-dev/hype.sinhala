using System;
using System.Text;

namespace Hype.Sinhala
{
    internal static class ConverterTests
    {
        private static int checks;
        private static int errors;
        private static string ToFm(string s) { return Legacy.Convert(s,true).Text; }
        private static string ToSi(string s) { return Legacy.Convert(s,false).Text; }
        private static void Check(string label, string expected, string actual)
        {
            checks++;
            if (actual == expected) return;
            if (++errors<=20) Console.WriteLine("{0}: expected [{1}], got [{2}]",label,expected,actual);
        }
        private static void Known(string si, string fm)
        {
            Check("encode "+si,fm,ToFm(si));
            Check("decode "+fm,si,ToSi(fm));
        }
        private static void RoundTrip(string text)
        {
            string fm=ToFm(text);
            Check("round trip "+fm,text,ToSi(fm));
            Check("no unconverted Sinhala", "False", Legacy.Convert(text,true).HasUnmapped.ToString());
        }

        // Expected values were checked using the public keyboard's text field.
        // Test individual keys as well as complete words and intermediate states.
        internal static void PhoneticCases(Action<string,string> verify)
        {
            string[] cases={
                "a=අ b=බ් c=ක් d=ඩ් e=එ f=ෆ් g=ග් h=හ් i=ඉ j=ජ් k=ක් l=ල් m=ම් n=න් o=ඔ p=ප් q=ද් r=ර් s=ස් t=ට් u=උ v=ව් w=ව් x=ං y=ය් z=ེ",
                "A=ඇ B=ඹ් C=ක් D=ඪ් E=ඓ F=ෆ් G=ඝ් H=ඃ I=ඊ J=ඣ් K=ක් L=ළ් M=ම් N=ණ් O=ඔ P=ඵ් Q=ද් R=ඍ S=ෂ් T=ඨ් U=උ V=ව් W=ව් X=ඞ Y=ය් Z=ེ",
                "aa=ආ Aa=ඈ AA=ඈ ae=අඑ aee=අඒ ii=ඊ uu=ඌ Ru=ඎ Ruu=ඎඋ ee=ඒ ai=ඓ oo=ඕ au=ඖ ou=ඖ ooa=ඕඅ ei=එඉ aei=අඑඉ",
                "ka=ක kha=ඛ ga=ග gha=ඝ Xa=ඞඅ zga=ඟ ca=ක cha=ච chha=ඡ ja=ජ jha=ජ්හ Ja=ඣ zka=ඤ zha=ඥ zja=ඦ",
                "ta=ට Ta=ඨ da=ඩ Da=ඪ Na=ණ zda=ඬ tha=ත thha=ථ dha=ද qa=ද dhha=ධ qha=ධ na=න zdha=ඳ zqa=ඳ",
                "pa=ප pha=ඵ ba=බ bha=භ ma=ම Ba=ඹ ya=ය ra=ර la=ල va=ව wa=ව sha=ශ Sa=ෂ Sha=ෂ sa=ස ha=හ La=ළ Lu=ළු fa=ෆ",
                "kaa=කා kA=කැ kAa=කෑ kAA=කෑ ki=කි kii=කී ku=කු kuu=කූ kru=ක්ෘ kruu=ක්ෲ kR=කෘ kRu=කෲ ke=කෙ kee=කේ kai=කෛ kE=ක්ඓ ko=කො koo=කෝ kau=කෞ kou=කොඋ",
                "kaH=කඃ kax=කං kazn=කං kaX=කඞ kya=ක්‍ය kra=ක්‍ර kI=ක්ඊ kU=කු kO=කො kOa=කොඅ kUu=කූ kIa=ක්ඊඅ kaai=කාඉ kae=කඑ kaee=කඒ",
                "kiya=කිය kiyanna=කියන්න kiiu=කීඋ koe=කොඑ keei=කේඉ ky=ක්‍ය් kyaa=ක්‍යා kri=ක්‍රි kr=ක්‍ර් krr=ක්‍ර්‍ර් krA=ක්‍රැ kree=ක්‍රේ kro=ක්‍රො kx=ක්ං kH=ක්ඃ",
                "ammaa=අම්මා sixhala=සිංහල sinhala=සින්හල shrii=ශ්‍රී srii=ස්‍රී shri=ශ්‍රි lankaa=ලන්කා laxkaa=ලංකා aayuboowan=ආයුබෝවන්",
                "ayubowan=අයුබොවන් laxxa=ලංංඅ dharMaya=දර්මය viDhyaa=විඪ්හ්‍යා vidhyaawa=විද්‍යාව prashna=ප්‍රශ්න lassanai=ලස්සනෛ",
                "kaA=කඇ kaR=කඍ kaaA=කාඇ kAaa=කෑඅ AAa=ඈඅ aA=ඇ aAa=ඈ AAi=ඈඉ AAU=ඈඋ iI=ඉඊ Ii=ඊඉ II=ඊඊ iiO=ඊඔ uU=ඌ UU=ඌ Uu=ඌ oO=ඕ Oo=ඕ OO=ඕ aU=ඖ Ou=ඖ OU=ඖ",
                "zn=ං zN=ණ් zc=ක් zb=බ් zm=ම් zt=ට් zl=ල් zy=ය් zf=ෆ් zs=ස් zr=ර් zA=ඇ za=අ zng=ංග් Kh=ඛ් Ch=ච් GH=ඝ්ඃ Gh=ඝ්හ් Ph=ඵ්හ් Bh=ඹ්හ් Th=ථ් Dh=ඪ්හ් Qh=ධ් Sh=ෂ් SH=ෂ්ඃ",
                "KhA=ඛැ Jha=ඣ්හ rA=රැ ru=රු RU=ඎ rU=රු raa=රා rya=ර්‍ය ry=ර්‍ය් ra=ර rae=රඑ krU=ක්ෘ kRi=කෘඉ SY=ෂ්‍ය් kY=ක්‍ය් xh=ංහ් xx=ංං XX=ඞඞ",
                "zG=ඝ් zJ=ඣ් zD=ඪ් zQ=ඳ් zK=ඤ් zH=ඃ zB=ඹ් zz=ེ zX=ඞ zY=ය් hza=හ s'ha=ස්'හ k'ra=ක්'ර",
                "s=ස් si=සි six=සිං sixh=සිංහ් sixha=සිංහ sixhal=සිංහල් aay=ආය් aayu=ආයු aayub=ආයුබ් aayubo=ආයුබො aayuboo=ආයුබෝ aayuboow=ආයුබෝව් aayuboowa=ආයුබෝව",
                "kaaa=කාඅ Luu=ළූ kiri=කිරි krushi=ක්ෘශි sikuru=සිකුරු kirilli=කිරිල්ලි ndaa=න්ඩා godak=ගොඩක් kaia=කෛඅ api=අපි thiyenawaa=තියෙනවා oyaa=ඔයා visHwa=විස්ඃව dhenna=දෙන්න dhaayaa=දායා raajayaa=රාජයා"
            };
            foreach(string row in cases)
                foreach (string pair in row.Split(' '))
                {
                    string[] v=pair.Split('=');
                    verify(v[0], v[1]);
                }
        }
        private static void VerifyKeyboard()
        {
            PhoneticCases(delegate(string keys,string expected) {
                Check("key "+keys,expected,Singlish.Type(keys));
            });
            Check("punctuation","සිංහල, 2026!\r\nශ්‍රී ලංකා.",Singlish.Type("sixhala, 2026!\r\nshrii laxkaa."));
            Check("English is literal","sixhala x ABC",Singlish.Type("sixhala x ABC",Layout.English));
            Check("Wijesekara letters","් ඉ ජ ා ැ ‌ෙ ට ය ස ව න ක ප බ ද ච ු ර ි එ ම ඩ අ ං හ '",
                Singlish.Type("a b c d e f g h i j k l m n o p q r s t u v w x y z",Layout.Wijesekara));
            Check("Wijesekara shift","ෟ ඊ ඣ ෘ ෑ ෆ ඨ ්‍ය ෂ ළු ණ ඛ ඵ භ ධ ඡ ූ ඍ ී ඔ ඹ ඪ උ ඞ ශ \"",
                Singlish.Type("A B C D E F G H I J K L M N O P Q R S T U V W X Y Z",Layout.Wijesekara));
            Check("Wijesekara words","සිංහල ශ්‍රී ලංකා කොළඹ ආයුබෝවන්",Singlish.Type("isxy, Y\u0060S ,xld fld<U wdhqfndajka",Layout.Wijesekara));
            Check("Wijesekara signs","ක්‍රේ කෛ කෞ කෝ ඒ ආ ඇ ඈ ඌ ඎ ඕ ඖ ක්‍ෂ",Singlish.Type("fl\u0060a ffl flA flda ta wd we wE WA RD Ta TA l\\I",Layout.Wijesekara));
        }

        public static int Main()
        {
            Console.OutputEncoding = new UTF8Encoding(false);
            Known("සිංහල","isxy,");
            Known("ශ්‍රී ලංකා","› ,xld");
            Known("ආයුබෝවන්","wdhqfndajka");
            Known("ලස්සනයි.",",iaikhs'");
            Known("කොළඹ","fld<U");
            Known("අකුරු","wl=re");
            Known("විශ්වවිද්‍යාලය","úYajúoHd,h");
            Known("හෙළකුරු","fy<l=re");
            Known("ප්‍රේමය","fm%auh");
            Known("කැ කෑ කි කී කු කූ කෙ කේ කෛ කො කෝ කෞ","le lE ls lS l= l+ fl fla ffl fld flda fl!");
            Known("රු රූ රැ රෑ රි රී ර්","re rE / ? ß Í ¾");
            Known("දැ දි දී දු දූ ලු ලූ","oe È § ÿ ¥ ¨ Æ");
            Known("ක, ක. ක? ක! (ක) 50%","l\" l' l@ læ ^l& 50]");
            Known("අ ආ ඇ ඈ ඉ ඊ උ ඌ ඍ ඎ එ ඒ ඓ ඔ ඕ ඖ","w wd we wE b B W W! R RD t tA ft T ´ T!");
            Known("සිංහල\r\nශ්‍රී ලංකා\t2026","isxy,\r\n› ,xld\t2026");
            Known("කේක්","flala");
            Known("ක්‍ෂේත්‍රය","fËa;%h");
            Check("alternate","ශ්‍රී ලංකා",ToSi("Y%S ,xld"));
            Check("alternate base","විමිදි",ToSi("jsusos"));
            Check("escaped English","සිංහල English 123!",ToSi("isxy, [[English 123!]]"));
            Check("mixed English","isxy, GitHub.com user@host.com",ToFm("සිංහල GitHub.com user@host.com"));
            Check("ASCII only","See www.example.com!",ToFm("See www.example.com!"));
            Check("split vowels",ToFm("කේ කො කෝ කෞ"), ToFm("කේ කො කෝ කෞ"));
            Check("preserve combining marks","l e\u0301 😃",ToFm("ක e\u0301 😃"));
            Known("ඦ ඏ ඐ ඤ ඥ ඞ","\u0060c Ì Ï [ { Ù");
            Known("ඨි ඨී ථි ථී ඵි ඵී ද්‍ර ඳැ රේ","À Á Ó Ò Ý Ú ø |e fra");
            Check("preserve unsupported","෴",ToFm("෴"));
            Check("flag unsupported","True",Legacy.Convert("෴",true).HasUnmapped.ToString());
            Check("mixed warning","True",Legacy.Convert("ක hello",true).HasLatin.ToString());
            Check("empty","",ToFm(""));
            Check("empty reverse","",ToSi(""));
            Check("typing","ආයුබෝවන්! මම සිංහල ලියනවා.",Singlish.Type("aayuboowan! mama sixhala liyanawaa."));
            Check("typing English","ශ්‍රී ලංකා / Windows",Singlish.Type("shrii laxkaa / [[Windows]]"));
            Check("typing cluster","ක්‍රියා විද්‍යාව",Singlish.Type("kriyaa vidhyaawa"));
            Check("typing existing","කමල් 123, කමල්",Singlish.Type("කමල් 123, kamal"));
            Check("typed words are not guessed","සින්හල ස්‍රි ලන්කා අයුබොවන් ලස්සනෛ",Singlish.Type("sinhala sri lankaa ayubowan lassanai"));
            Check("typing nasal","සංගමය අංක",Singlish.Type("saxgamaya axka"));
            Check("typing plain","මට සිංහල ලියන්න පුළුවන්",Singlish.Type("mata sixhala liyanna puLuwan"));
            VerifyKeyboard();
            foreach (char c in Legacy.Consonants)
            {
                foreach (string extra in new[] { "", "්‍ර", "්‍ය" })
                {
                    string stem=c+extra;
                    RoundTrip(stem);
                    foreach (char m in Legacy.Marks) RoundTrip(stem+m);
                }
                if (c!='ර' && c!='ය')
                    foreach (char m in Legacy.Marks) RoundTrip("ර්‍"+c+m);
            }
            foreach (string line in new[] {
                "අද හරිම ලස්සන දවසක්.", "පරිගණක විද්‍යාව සහ තාක්ෂණය",
                "ශ්‍රී ලංකාවේ සුන්දරත්වය", "නිල් අහසේ තරු දිලිසෙනවා.",
                "කොළ පාට ගස් යට අපි හිටියා.", "සිංහල අකුරු ලියමු.",
                "වෙල් යාය දිගේ ඇවිද යමු!", "ආදරණීය අම්මා සහ තාත්තා",
                "බදුල්ල මහනුවර දඹුල්ල මාතලේ", "ප්‍රශ්න හා පිළිතුරු",
                "පුංචි කුරුල්ලෙක් කීචි බීචි ගෑවා.", "ඡන්දය භාෂා කථනය ධීවර ධර්මය",
                "සෞඛ්‍යය අධ්‍යාපනය ස්තූතියි මෛත්‍රී", "ආර්ථිකය අර්‍ථය සූර්යයා"
            }) RoundTrip(line);

            var block=new StringBuilder();
            for (int j=0; j<5000; j++) block.Append("ආයුබෝවන් ශ්‍රී ලංකා!\r\n");
            RoundTrip(block.ToString());
            Console.WriteLine("{0} checks, {1} failures.",checks,errors);
            return errors==0 ? 0 : 1;
        }
    }
}
