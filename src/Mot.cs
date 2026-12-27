using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Windows.Input;
using System.Windows.Documents;
using System.Text.RegularExpressions;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;
class Mot {
 static Window w;
 static List<string[]> words=new List<string[]>();
 static Random rng=new Random();
 static int pick=-1;
 static DateTime day;
 static string state=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"MotDuJourWidget","daily.txt");
 static T Get<T>(string key){return (T)w.FindName(key);}
 static Stream Resource(string key){return Assembly.GetExecutingAssembly().GetManifestResourceStream(key);}
 static string DayKey(DateTime d){return d.ToString("yyyyMMdd",CultureInfo.InvariantCulture);}
 static void Save(){
 try{Directory.CreateDirectory(Path.GetDirectoryName(state));File.WriteAllLines(state,new[]{DayKey(day),pick.ToString(),w.Topmost.ToString(),((int)w.Left).ToString(),((int)w.Top).ToString()});}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static void Load(DateTime today){
 var area=SystemParameters.WorkArea;
 w.Left=Math.Max(area.Left,area.Right-w.Width-12);w.Top=area.Top+10;
 try{var lines=File.ReadAllLines(state);int n,x,y;
 if(lines.Length==5 && int.TryParse(lines[1],out n)&&n>=0&&n<words.Count){
 pick=n;if(lines[0]==DayKey(today))day=today;
 w.Topmost=lines[2]=="True";
 if(int.TryParse(lines[3],out x)&&int.TryParse(lines[4],out y)&&area.Contains(new Rect(x,y,w.Width,480))){w.Left=x;w.Top=y;}
 }}catch(IOException){}catch(UnauthorizedAccessException){}
 }
 static void Change(DateTime now,bool force){
 if(!force&&day==now.Date&&pick>=0)return;
 int next;do{next=rng.Next(words.Count);}while(pick>=0&&words[next][0]==words[pick][0]);
 pick=next;day=now.Date;Show();Save();
 }
 static void Show(){
 var a=words[pick];
 Get<TextBlock>("date").Text=day.ToString("ddd, MMM d",CultureInfo.InvariantCulture).ToUpperInvariant();
 Get<TextBlock>("rank").Text="Rank "+(pick+1).ToString("N0",CultureInfo.InvariantCulture)+" / "+words.Count.ToString("N0",CultureInfo.InvariantCulture);
 Get<TextBlock>("word").Text=a[0];Get<TextBlock>("ipa").Text=a[1];Get<TextBlock>("meaning").Text=a[2];
 var t=Get<TextBlock>("example");t.Inlines.Clear();
 var m=Regex.Match(a[3],@"(?<!\p{L})"+Regex.Escape(a[0])+(a[0].EndsWith("'")?"":@"(?!\p{L})"),RegexOptions.IgnoreCase|RegexOptions.CultureInvariant);
 if(!m.Success)t.Inlines.Add(new Run(a[3]));
 else{t.Inlines.Add(new Run(a[3].Substring(0,m.Index)));t.Inlines.Add(new Run(m.Value){FontWeight=FontWeights.Bold,Foreground=Get<TextBlock>("word").Foreground});t.Inlines.Add(new Run(a[3].Substring(m.Index+m.Length)));}
 }
 static void Pin(){Get<Button>("pin").Background=w.Topmost?Brushes.LightSteelBlue:Brushes.Transparent;Get<Button>("pin").ToolTip=w.Topmost?"Unpin":"Keep on top";}
 static void Test(){
 state=Path.GetFullPath("teststate.txt");var today=DateTime.Today;
 Load(today);Change(today,true);int first=pick;pick=-1;day=DateTime.MinValue;Load(today);Change(today,false);if(first!=pick)throw new Exception("restore");
 Change(today.AddDays(1),false);if(first==pick)throw new Exception("date");
 for(int i=0;i<500;i++){string last=words[pick][0];Change(today,true);if(words[pick][0]==last)throw new Exception("repeat");}
 foreach(var item in new[]{0,words.Count-1,words.IndexOf(words.OrderByDescending(row=>row[0].Length).First())}){
 pick=item;Show();
 var root=(FrameworkElement)w.Content;root.Measure(new Size(380,Double.PositiveInfinity));root.Arrange(new Rect(0,0,380,root.DesiredSize.Height));root.UpdateLayout();
 var bmp=new RenderTargetBitmap(380,(int)Math.Ceiling(root.DesiredSize.Height),96,96,PixelFormats.Pbgra32);bmp.Render(root);var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bmp));using(var output=File.Create("preview-"+item+".png"))encoder.Save(output);}
 File.WriteAllText("passed.txt","Verified "+words.Count);
 }
 [STAThread]static void Main(string[] args){
 bool testing=args.Contains("--test");
 try{
 using(var reader=new StreamReader(new GZipStream(Resource("words"),CompressionMode.Decompress))){string line;while((line=reader.ReadLine())!=null)words.Add(line.Split('\t'));}
 if(words.Count<2||words.Select(a=>a[0]).Distinct().Count()<2||words.Any(a=>a.Length!=4))throw new Exception("Dictionary error");
 w=(Window)System.Windows.Markup.XamlReader.Load(Resource("ui"));
 if(testing){Test();return;}
 var app=new Application();Load(DateTime.Today);Change(DateTime.Today,false);Show();Pin();
 Get<Button>("refresh").Click+=delegate{Change(DateTime.Today,true);};
 Get<Button>("quit").Click+=delegate{w.Close();};
 Get<Button>("min").Click+=delegate{w.WindowState=WindowState.Minimized;};
 Get<Button>("pin").Click+=delegate{w.Topmost=!w.Topmost;Pin();Save();};
 w.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e){if(e.ButtonState==MouseButtonState.Pressed){w.DragMove();Save();}};
 w.KeyDown+=delegate(object sender,KeyEventArgs e){if(e.Key==Key.F5)Change(DateTime.Today,true);};
 var timer=new DispatcherTimer{Interval=TimeSpan.FromSeconds(5)};timer.Tick+=delegate{Change(DateTime.Today,false);};timer.Start();
 w.Activated+=delegate{Change(DateTime.Today,false);};
 w.SizeChanged+=delegate{var area=SystemParameters.WorkArea;if(w.Top>=area.Top&&w.Top<area.Bottom&&w.Top+w.ActualHeight>area.Bottom)w.Top=Math.Max(area.Top,area.Bottom-w.ActualHeight);};
 app.Run(w);
 }catch(Exception ex){if(testing)File.WriteAllText("error.txt",ex.ToString());else MessageBox.Show(ex.Message,"Mot du jour");}
 }
}



