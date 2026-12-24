using System; using System.Collections.Generic; using System.Drawing; using System.Globalization;
using System.IO; using System.Reflection; using System.Runtime.InteropServices; using System.Text; using System.Windows.Forms;
namespace DecimalTimeCalculator {
 static class Dump {
  static string Out;
  static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
  [StructLayout(LayoutKind.Sequential, CharSet=CharSet.Unicode)] class LF { public int H,W,E,O,Wt; public byte I,U,S,C,OP,CP,Q,P; [MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)] public string Face; }
  [DllImport("gdi32.dll",CharSet=CharSet.Unicode)] static extern int GetObject(IntPtr h,int n,[Out] LF lf);
  static void Save(string name, StringBuilder sb){ File.WriteAllText(Path.Combine(Out,name), sb.ToString(), new UTF8Encoding(false)); }
  // Printable ASCII stays; everything else is \uXXXX, so no fixture row can be mangled by an editor.
  static string Q(string s){ StringBuilder b=new StringBuilder(); foreach(char c in s){ if(c=='\\') b.Append("\\\\"); else if(c<32||c>126) b.Append("\\u").Append(((int)c).ToString("x4")); else b.Append(c);} return b.ToString(); }
  static string Head(string what){ return "# "+what+"\n# Generated 2026-12-23 by running the C# v1.21 source. Not written by hand.\n# Tab separated. Inputs and texts are ASCII with \\uXXXX escapes and \\\\ for a backslash.\n"; }
  [STAThread] static void Main(string[] a){
   Out=a[0]; Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
   Hours(); Clock(); Space(); Colors(); Fonts(); Files(); Layout();
  }
  static void Hours(){
   StringBuilder s=new StringBuilder(Head("ReadHours: input, ok|!, tidied hours or error"));
   foreach(string t in new[]{"","   ","20","20.","20.0",".5"," 13.5 ","-1.5","+4","-0","-.0","007.2","10000","-10000","20=","2 0","\u22121.5","\u00a08.0\ufeff","abc","20-3","4 x 2","-","--1",".","20.55","10001","-10000.1","10000.1","1e3","\u0661","1\u00852",new string('9',400)}){
    string h; string e=TimeMath.ReadHours(t,out h); s.Append(Q(t)).Append('\t').Append(e==null?"ok":"!").Append('\t').Append(Q(e??h)).Append('\n'); }
   Save("hours-cases.tsv",s);
   s=new StringBuilder(Head("CompareStartToHours: expression, hours, sign (-1 lower, 0 equal, 1 higher)"));
   foreach(string[] c in new[]{new[]{"20-3","20.0"},new[]{"20.-3","20.0"},new[]{"+20-3","20.0"},new[]{"6-3","20.0"},new[]{"21-5","20.0"},new[]{"0.1","0.0"},new[]{"0-1.5","0.0"},new[]{"-0","0.0"},new[]{"-1.5+1","-1.5"},new[]{"-1.4","-1.5"},new[]{"-2","-1.5"},new[]{"19.9+5","20.0"}})
    s.Append(c[0]).Append('\t').Append(c[1]).Append('\t').Append(Math.Sign(TimeMath.CompareStartToHours(TimeMath.Evaluate(c[0]),c[1]))).Append('\n');
   Save("hours-compare-cases.tsv",s);
  }
  static void Clock(){
   StringBuilder s=new StringBuilder(Head("Clock parse: input, minutes since midnight, display   |   input, !, error"));
   List<string> l=new List<string>(new[]{"10:47 am","2:24 pm","2:24pm","2:24 p.m.","2:24 p.m","2:24 p","2:24 a","2:24 pm.","2:24 PM","12:00 am","12:30 am","12:00 pm","12:30 pm","14:13","14:13 am","00:30","00:30 pm","0:05","23:59","2:24","1413","947","947 pm","0000","1260","2400","2.24 pm","10.47 am","14.13","9am","9 am","2pm","12am","12pm","11 p.m.","0am","13pm","24pm","2:24\u00a0pm","\ufeff2:24","",
     "   ","pm",".","half past two","24:00","10:60","24:60","10:47:30","10:7","1\u0664:13","9","14","10.4","10.4 pm","10.","2:24 ampm","2:24 m","2:24 mm","2:24 ....","2:24 a.p","123 45","12345","-2:24","2:24 p..",":30","100:00","2:24\u0085pm"});
   foreach(string t in l){ string e; ClockValue v=ClockTime.Parse(t,out e); s.Append(Q(t)).Append('\t'); if(v==null) s.Append("!\t").Append(Q(e)); else s.Append(v.MinutesSinceMidnight).Append('\t').Append(v.Display); s.Append('\n'); }
   Save("clock-cases.tsv",s);
   s=new StringBuilder(Head("Gap, first minus second, in minutes: minutes, H:MM text, decimal text"));
   foreach(int m in new[]{0,3,5,6,59,60,125,510,1439,-1,-3,-5,-6,-59,-60,-120,-125,-1439}) s.Append(m).Append('\t').Append(ClockTime.FormatGap(m)).Append('\t').Append(TimeMath.FormatDecimal(TimeMath.MinutesToDecimalTime(m).DecimalValue)).Append('\n');
   Save("gap-cases.tsv",s);
  }
  static void Space(){
   StringBuilder s=new StringBuilder(Head("Every UTF-16 unit the engine strips as a space, in hex. All 65,536 were tried; no other is stripped."));
   for(int i=0;i<65536;i++) if(TimeMath.IsExpressionSpace((char)i)) s.Append(i.ToString("x4")).Append('\n');
   Save("expression-spaces.txt",s);
  }
  static string H(Color c){ return c.R.ToString("x2")+c.G.ToString("x2")+c.B.ToString("x2"); }
  static void Colors(){
   StringBuilder s=new StringBuilder(Head("Category shades in display order: name, base, dark, tint, soft, mid, line"));
   foreach(string n in Categories.Names){ Shades h=Categories.ShadesFor(n); s.Append(n); foreach(Color c in new[]{h.Base,h.Dark,h.Tint,h.Soft,h.Mid,h.Line}) s.Append('\t').Append(H(c)); s.Append('\n'); }
   s.Append("# Fixed palette: name, colour\n");
   foreach(FieldInfo f in typeof(Categories).GetFields(BindingFlags.Public|BindingFlags.Static)) if(f.FieldType==typeof(Color)) s.Append(f.Name).Append('\t').Append(H((Color)f.GetValue(null))).Append('\n');
   Save("colors.tsv",s);
  }
  static void Fonts(){
   StringBuilder s=new StringBuilder(Head("LOGFONT lfHeight Windows was given: CSS px, scale, lfHeight\n# Sans is "+Theme.SansName+", mono is "+Theme.MonoName+" on the PC that made this"));
   foreach(double sc in new[]{1.0,1.25,1.5,1.75,2.0}){ Theme.Scale=sc; foreach(double px in new[]{10,11,11.5,12,12.5,13.5,15,16,24.0}){ LF lf=new LF(); IntPtr h=Theme.Sans(px).ToHfont(); GetObject(h,Marshal.SizeOf(typeof(LF)),lf); s.Append(px.ToString(Inv)).Append('\t').Append(sc.ToString(Inv)).Append('\t').Append(lf.H).Append('\n'); } }
   Theme.Scale=1; Save("font-heights.tsv",s);
  }
  static void Files(){
   Dictionary<string,CategoryState> st=new Dictionary<string,CategoryState>(); foreach(string n in Categories.Names) st[n]=new CategoryState();
   st["Vacation"].Hours="13.5"; st["Vacation"].Note="Plain.\r\nCaf\u00e9 \u2212 \ud83d\ude00 \"quoted\" back\\slash\ttab /"; st["Vacation"].History.Add(new HistoryEntry("20.0 - 6.5","13.5")); st["Vacation"].History.Add(new HistoryEntry("4.5 \u00d7 2","9.0"));
   st["HIL"].Hours="-1.0"; st["HIL"].Note="web line\nbreak"; st["CTO"].Note="lone high \ud83d and lone low \ude00 end"; st["SLS"].Note="control \u0001 and \u007f and \u2028";
   for(int i=9;i>=0;i--) st["Misc"].History.Add(new HistoryEntry(i+".0",i+".0"));
   File.WriteAllText(Path.Combine(Out,"csharp-v1.21-export.json"),SessionStore.BuildJson(st),new UTF8Encoding(false));
   StringBuilder s=new StringBuilder(Head("Import files in the import folder: file, then one of\n#   ok <tab> summary      ! <tab> error text\n# summary per category: name[history count|note|hours, or - when the file does not say]; then changed=true|false"));
   Dictionary<string,byte[]> f=new Dictionary<string,byte[]>(); UTF8Encoding u=new UTF8Encoding(false);
   Action<string,string> T=delegate(string n,string t){ f[n]=u.GetBytes(t); };
   string g="{\"data\":{\"CTO\":{\"history\":[],\"note\":\"x\"}}";
   T("ok-v1.5-style.json","{\"app\":\"Decimal Time Calculator\",\"version\":\"1.4\",\"exportedAt\":\"2026-01-02T03:04:05.678Z\",\"data\":{\"HIL\":{\"history\":[{\"expr\":\"4.6\",\"value\":\"4.6\"}],\"note\":\"kept\"}}}");
   T("ok-array-clears.json","{\"data\":{\"CTO\":[]}}"); T("ok-hours-number.json","{\"data\":{\"CTO\":{\"hours\":20}}}"); T("ok-hours-null.json","{\"data\":{\"CTO\":{\"hours\":null}}}"); T("ok-hours-empty.json","{\"data\":{\"CTO\":{\"hours\":\"\"}}}"); T("ok-hours-words.json","{\"data\":{\"CTO\":{\"hours\":\"lots\"}}}"); T("ok-hours-sum.json","{\"data\":{\"CTO\":{\"hours\":\"20-3\"}}}"); T("ok-hours-untidy.json","{\"data\":{\"CTO\":{\"hours\":\" 20. \"}}}");
   T("ok-bad-entries-dropped.json","{\"data\":{\"SLS\":{\"history\":[{\"expr\":\"4.6\"},{\"value\":\"4.6\"},{\"expr\":\"4.6\",\"value\":\"4.6\"},\"no\",null,[]],\"note\":7}}}");
   StringBuilder m=new StringBuilder("{\"data\":{\"CTO\":{\"history\":["); for(int i=0;i<25;i++) m.Append(i>0?",":"").Append("{\"expr\":\"").Append(i).Append("\",\"value\":\"0.0\"}"); T("ok-25-entries.json",m+"]}}}");
   T("ok-repeated-key.json","{\"data\":{\"CTO\":{\"note\":\"a\",\"note\":\"b\"}}}"); T("ok-huge-number.json",g+",\"n\":"+new string('9',400)+"}"); T("ok-1e999.json",g+",\"n\":-1e999}"); T("ok-escaped-nul.json","{\"data\":{\"CTO\":{\"note\":\"a\\u0000b\"}}}"); T("ok-lone-surrogate.json","{\"data\":{\"CTO\":{\"note\":\"\\ud83d|\\ude00\"}}}"); T("ok-escaped-pair.json","{\"data\":{\"CTO\":{\"note\":\"\\ud83d\\ude00\"}}}");
   f["ok-bom.json"]=new UTF8Encoding(true).GetPreamble(); List<byte> bb=new List<byte>(f["ok-bom.json"]); bb.AddRange(u.GetBytes(g+"}")); f["ok-bom.json"]=bb.ToArray();
   T("ok-skips-non-objects.json","{\"data\":{\"CTO\":{},\"HIL\":\"s\",\"SLS\":5,\"Misc\":true,\"SLF\":null}}");
   T("bad-not-json.json","this is not json"); T("bad-empty.json",""); T("bad-no-data.json","{\"app\":\"x\"}"); T("bad-data-array.json","{\"data\":[]}"); T("bad-no-category.json","{\"data\":{\"Nonsense\":{}}}"); T("bad-top-array.json","[]"); T("bad-case-name.json","{\"data\":{\"vacation\":{}}}");
   int k=0; foreach(string n in new[]{"+5","05",".5","5.","1e","-","0x1","NaN","Infinity"}) T("bad-number-"+(++k)+".json",g+",\"n\":"+n+"}");
   T("bad-raw-control.json","{\"data\":{\"CTO\":{\"note\":\"a\tb\"}}}"); T("bad-raw-nul.json","{\"data\":{\"CTO\":{\"note\":\"a\0b\"}}}"); T("bad-escape-space.json","{\"data\":{\"CTO\":{\"note\":\"\\u 041\"}}}"); T("bad-escape-x.json","{\"data\":{\"CTO\":{\"note\":\"\\x41\"}}}"); T("bad-trailing-comma.json",g+",}"); T("bad-extra-text.json",g+"} x"); T("bad-nbsp.json","\u00a0"+g+"}"); T("bad-single-quotes.json","{'data':{}}"); T("bad-comment.json","/*c*/"+g+"}");
   T("ok-nested-200.json",g+",\"n\":"+new string('[',199)+new string(']',199)+"}"); T("bad-nested-201.json",g+",\"n\":"+new string('[',200)+new string(']',200)+"}"); T("bad-nested-50000.json",new string('[',50000));
   f["utf8-windows-1252.json"]=Encoding.GetEncoding(1252).GetBytes("{\"data\":{\"CTO\":{\"note\":\"caf\u00e9\"}}}"); f["utf8-utf16le.json"]=new List<byte>(Cat(Encoding.Unicode,g+"}")).ToArray(); f["utf8-utf16be.json"]=Cat(Encoding.BigEndianUnicode,g+"}"); f["utf8-utf32.json"]=Cat(Encoding.UTF32,g+"}");
   List<byte> sur=new List<byte>(u.GetBytes("{\"data\":{\"CTO\":{\"note\":\"")); sur.AddRange(new byte[]{0xED,0xA0,0xBD}); sur.AddRange(u.GetBytes("\"}}}")); f["utf8-raw-surrogate.json"]=sur.ToArray();
   List<string> names=new List<string>(f.Keys); names.Sort(StringComparer.Ordinal);
   foreach(string n in names){ string p=Path.Combine(Out,"import",n); File.WriteAllBytes(p,f[n]); s.Append(n).Append('\t'); string r; try { ImportResult x=SessionStore.ParseImport(SessionStore.ReadImportText(p)); if(!x.Ok) r="!\t"+x.Error; else { StringBuilder q=new StringBuilder("ok\t"); foreach(string c in Categories.Names) if(x.Found.ContainsKey(c)){ CategoryState z=x.Found[c]; q.Append(c+"["+z.History.Count+"|"+Q(z.Note)+"|"+(z.Hours==null?"-":"'"+z.Hours+"'")+"] "); } r=q+"changed="+(x.TextWasChanged?"true":"false"); } } catch(DecoderFallbackException){ r="!\tnot UTF-8 (the decoder refused it; see the message text in the blueprint)"; }
    if((n.StartsWith("ok")&&r[0]=='!')||(n.StartsWith("bad")&&r[0]!='!')||(n.StartsWith("utf8")&&!r.StartsWith("!\tnot"))) Console.WriteLine("SURPRISE "+n+" "+r); s.Append(r).Append('\n'); }
   Save("import-cases.tsv",s);
  }
  static byte[] Cat(Encoding e,string t){ List<byte> b=new List<byte>(e.GetPreamble()); b.AddRange(e.GetBytes(t)); return b.ToArray(); }
  static string Real; static void Layout(){
   HashSet<string> seen=new HashSet<string>(); StringBuilder s=new StringBuilder(Head("Control positions: window, scale, client WxH, type, name, x, y, w, h (in the parent window's client area)\n# name is the accessible name, or the text when there is none. Scroll bars cost 17px and the menu strip 24px here at every scale, because the scale was set by the test and not by Windows."));
   foreach(double sc in new[]{1.0,1.25,1.5,2.0}){ Theme.Scale=sc;
    foreach(Size z in new[]{new Size(1480,900),new Size(1100,800),new Size(900,700),new Size(684,561)}){
     using(MainForm f=new MainForm()){ f.StartPosition=FormStartPosition.Manual; f.ShowInTaskbar=false; f.Location=new Point(-30000,-30000); f.Show(); f.ClientSize=new Size((int)(z.Width*sc),(int)(z.Height*sc)); Application.DoEvents(); foreach(Control g in f.Controls) if(g.GetType().Name=="CardGrid") Real=g.Width+"x"+g.Bottom; if(seen.Add(sc+Real)) Walk(s,"main",sc,f,f); f.GetType().GetField("_dirty",BindingFlags.NonPublic|BindingFlags.Instance).SetValue(f,false); f.Close(); } }
    foreach(Form d in new Form[]{new TimeCalculatorForm(),new ReferenceTableForm(),new AboutForm()}) using(d){ d.StartPosition=FormStartPosition.Manual; d.Location=new Point(-30000,-30000); d.Show(); Application.DoEvents(); Real=d.ClientSize.Width+"x"+d.ClientSize.Height; Walk(s,d.GetType().Name,sc,d,d); d.Close(); } }
   Theme.Scale=1; Save("layout.tsv",s);
  }
  static void Walk(StringBuilder s,string w,double sc,Form f,Control p){ foreach(Control c in p.Controls){ Point o=f.PointToClient(c.PointToScreen(Point.Empty)); if(!(c is MenuStrip)) s.Append(w+"\t"+sc.ToString(Inv)+"\t"+Real+"\t"+c.GetType().Name+"\t"+Q((c.AccessibleName??c.Text).Split('\n')[0])+"\t"+o.X+"\t"+o.Y+"\t"+c.Width+"\t"+c.Height+"\n"); if(!(c is MenuStrip)) Walk(s,w,sc,f,c); } }
 } }
