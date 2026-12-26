using QuickLook.Common.Plugin;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage;
using System.Threading;
using System.Runtime.InteropServices.WindowsRuntime;

namespace QuickLook.Plugin.LiveText {
public sealed class Plugin : IViewer {
  LiveTextPanel panel;
  static readonly HashSet<string> Ext = new HashSet<string>(StringComparer.OrdinalIgnoreCase){".png",".jpg",".jpeg",".jfif",".bmp",".tif",".tiff"};
  public int Priority => 1000;
  public void Init(){}
  public bool CanHandle(string p)=>File.Exists(p)&&Ext.Contains(System.IO.Path.GetExtension(p));
  BitmapImage prepared;
  string preparedPath;
  static BitmapImage ReadImage(string path){
    using(var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
      var bmp=new BitmapImage();
      bmp.BeginInit(); bmp.CacheOption=BitmapCacheOption.OnLoad; bmp.StreamSource=file;
      bmp.EndInit(); bmp.Freeze(); return bmp;
    }
  }
  public void Prepare(string p, ContextObject c){
    prepared=null;
    try { prepared=ReadImage(p); preparedPath=p;
      c.SetPreferredSizeFit(new Size(prepared.PixelWidth,prepared.PixelHeight),.8);
    } catch { c.PreferredSize=new Size(900,650); }
  }
  public void View(string p, ContextObject c){
    var bmp=preparedPath==p?prepared:null; prepared=null;
    panel?.Dispose(); panel=new LiveTextPanel(bmp??ReadImage(p));
    c.ViewerContent=panel; c.Title=System.IO.Path.GetFileName(p); c.IsBusy=false;
  }
  public void Cleanup(){ prepared=null; panel?.Dispose(); panel=null; }
}
sealed class LiveTextPanel : Grid, IDisposable {
  readonly Canvas overlay=new Canvas();
  readonly List<WordBox> words=new List<WordBox>();
  Point start; Rectangle drag; bool dragging,all; volatile bool disposed;
  readonly CancellationTokenSource cancel=new CancellationTokenSource();
  Task worker;
  public LiveTextPanel(BitmapImage bmp){
    Background=Brushes.Transparent;
    var stage=new Grid{Width=bmp.PixelWidth,Height=bmp.PixelHeight};
    stage.Children.Add(new Image{Source=bmp,Stretch=Stretch.Fill,SnapsToDevicePixels=true});
    stage.Children.Add(overlay);
    Children.Add(new Viewbox{Stretch=Stretch.Uniform,Child=stage});
    overlay.Background=Brushes.Transparent;
    overlay.MouseLeftButtonDown+=Down; overlay.MouseMove+=Move; overlay.MouseLeftButtonUp+=Up;
    PreviewKeyDown+=OnKey; Focusable=true;
    Loaded+=(s,e)=>{if(!disposed && worker==null){Focus(); Start(bmp);}};
  }
  void Start(BitmapImage bmp){
    var token=cancel.Token;
    worker=Task.Run(()=>RunOcr(bmp,token),token);
  }
  async Task RunOcr(BitmapSource bmp,CancellationToken token){
    try{
      var eng=OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US")) ?? OcrEngine.TryCreateFromUserProfileLanguages();
      if(eng==null)return;
      var zh=OcrEngine.AvailableRecognizerLanguages.FirstOrDefault(l=>l.LanguageTag.StartsWith("zh",StringComparison.OrdinalIgnoreCase));
      var second=zh==null||eng.RecognizerLanguage.LanguageTag==zh.LanguageTag?null:OcrEngine.TryCreateFromLanguage(zh);
      var found=new List<WordBox>(); int lineBase=0;
      int w=bmp.PixelWidth,h=bmp.PixelHeight;
      double limit=Math.Min(4096,(int)OcrEngine.MaxImageDimension);
      async Task Scan(Int32Rect area,double scale){
        token.ThrowIfCancellationRequested();
        BitmapSource image=bmp;
        if(area.Width!=w||area.Height!=h)image=new CroppedBitmap(bmp,area);
        if(scale!=1)image=new TransformedBitmap(image,new ScaleTransform(scale,scale));
        if(image.Format!=PixelFormats.Pbgra32)image=new FormatConvertedBitmap(image,PixelFormats.Pbgra32,null,0);
        int x=image.PixelWidth,y=image.PixelHeight;
        var bytes=new byte[checked(x*y*4)];
        image.CopyPixels(bytes,x*4,0);
        token.ThrowIfCancellationRequested();
        using(var sb=SoftwareBitmap.CreateCopyFromBuffer(bytes.AsBuffer(),BitmapPixelFormat.Bgra8,x,y,BitmapAlphaMode.Premultiplied)){
          foreach(var engine in new[]{eng,second}){
            if(engine==null)continue;
            token.ThrowIfCancellationRequested();
            var result=await engine.RecognizeAsync(sb).AsTask(token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            AddResult(found,result,area.X,area.Y,(double)x/area.Width,(double)y/area.Height,ref lineBase,token);
          }
        }
      }
      async Task Publish(){
        token.ThrowIfCancellationRequested();
        var snapshot=BuildReadingFlow(found.Select(q=>new WordBox{Text=q.Text,Rect=q.Rect}).ToList(),token);
        await Dispatcher.InvokeAsync(()=>{
          if(disposed||dragging||(!all&&words.Any(q=>q.Selected)))return;
          Clear(); words.Clear(); words.AddRange(snapshot);
          if(all)SelectAll();
        },System.Windows.Threading.DispatcherPriority.Background,token);
      }
      var full=new Int32Rect(0,0,w,h);
      await Scan(full,Math.Min(1,Math.Min(limit/Math.Max(w,h),Math.Sqrt(3500000.0/w/h))));
      await Publish();
      await Task.Delay(160,token);
      // Magnify overlapping regions in source coordinates, including gaps and margins.
      int tile=Math.Min(1400,(int)limit/2);
      for(int top=0;top<h;top+=tile-96){
        for(int left=0;left<w;left+=tile-96){
          int width=Math.Min(tile,w-left),height=Math.Min(tile,h-top);
          await Scan(new Int32Rect(left,top,width,height),Math.Min(3.5,Math.Min(limit/Math.Max(width,height),Math.Sqrt(5500000.0/width/height))));
          if(left+width>=w)break;
        }
        await Publish();
        if(top+tile>=h)break;
      }
    }catch(OperationCanceledException){}catch(Exception ex){System.Diagnostics.Trace.WriteLine(ex);}
  }
  static void AddResult(List<WordBox> dst,OcrResult r,double ox,double oy,double sx,double sy,ref int lineBase,CancellationToken token){
    foreach(var line in r.Lines){token.ThrowIfCancellationRequested();int wi=0;foreach(var w in line.Words){var b=w.BoundingRect;var wb=new WordBox{Text=w.Text,Line=lineBase,Order=wi++,Rect=new Rect(ox+b.X/sx,oy+b.Y/sy,b.Width/sx,b.Height/sy)};
      
      if(sx>1.1 && w.Text.Length>=3 && w.Text.All(c=>c<128) && TextQuality(w.Text)>=6){
        var fragments=dst.Where(q=>Same(q,wb)&&q.Rect.Width<wb.Rect.Width*.75&&q.Text.Length<=2).ToList();
        if(fragments.Count>=2 && fragments.Sum(q=>q.Text.Length)<=w.Text.Length)
          foreach(var frag in fragments)dst.Remove(frag);
      }
      var prior=dst.FirstOrDefault(q=>Same(q,wb));
      if(prior==null)dst.Add(wb);
      else if(sx>1.1 && prior.Rect.Height<22 && b.Width/sx>prior.Rect.Width*.8 && b.Width/sx<prior.Rect.Width*1.25 &&
              TextQuality(w.Text)>=TextQuality(prior.Text) && w.Text.Length>=prior.Text.Length &&
              w.Text.All(c=>c<128) && prior.Text.All(c=>c<128) && !prior.Refined){
        prior.Text=w.Text;prior.Refined=true;
      }}lineBase++;}
  }
  static bool Same(WordBox a,WordBox b){ var i=Rect.Intersect(a.Rect,b.Rect); if(i.IsEmpty)return false; double m=Math.Min(a.Rect.Width*a.Rect.Height,b.Rect.Width*b.Rect.Height); return m>0 && i.Width*i.Height/m>.55; }
  static bool SpatialMatch(WordBox a,WordBox b){
    var i=Rect.Intersect(a.Rect,b.Rect); if(i.IsEmpty)return false;
    double aa=a.Rect.Width*a.Rect.Height, bb=b.Rect.Width*b.Rect.Height, m=Math.Min(aa,bb);
    double cy1=a.Rect.Top+a.Rect.Height*.5, cy2=b.Rect.Top+b.Rect.Height*.5;
    return m>0 && i.Width*i.Height/m>.45 && Math.Abs(cy1-cy2)<Math.Max(a.Rect.Height,b.Rect.Height)*.55;
  }
  static Rect LineBox(List<WordBox> g){double l=g.Min(w=>w.Rect.Left),t=g.Min(w=>w.Rect.Top),r=g.Max(w=>w.Rect.Right),b=g.Max(w=>w.Rect.Bottom);return new Rect(l,t,r-l,b-t);}
  static double LineOverlap(Rect a,Rect b){var i=Rect.Intersect(a,b);if(i.IsEmpty)return 0;double m=Math.Min(a.Width*a.Height,b.Width*b.Height);return m<=0?0:i.Width*i.Height/m;}
  static double LineScore(List<WordBox> g){string s=String.Join(" ",g.OrderBy(w=>w.Rect.Left).Select(w=>w.Text));double width=LineBox(g).Width;return s.Length*4+g.Sum(w=>TextQuality(w.Text))*2+Math.Min(width,1200)/40.0;}
  static int TextQuality(string s){
    if(String.IsNullOrWhiteSpace(s))return -99;
    s=s.Trim(); int letters=s.Count(Char.IsLetter), digits=s.Count(Char.IsDigit);
    int bad=s.Count(c=>!Char.IsLetterOrDigit(c)&&!Char.IsWhiteSpace(c)&&"$€£¥§.,:;!?()[]'-_/&+".IndexOf(c)<0);
    int q=(letters>=1?3:0)+(letters>=2?2:0)+(letters+digits>=2?2:0)+(bad==0?1:-5);
    if(s.Length==1&&letters==0&&digits==0)q-=6;
    return q;
  }
  static bool IsPlausibleText(string s,int q){
    if(String.IsNullOrWhiteSpace(s))return false; s=s.Trim();
    int letters=s.Count(Char.IsLetter), digits=s.Count(Char.IsDigit);
    bool price=(s.IndexOf('§')>=0||s.IndexOf('$')>=0||s.IndexOf('€')>=0||s.IndexOf('£')>=0||s.IndexOf('¥')>=0)&&digits>0;
    if(price)return true;
    if(letters>=2)return q>=5;                 // keeps short real words such as "by"
    if(letters==1&&digits>=1)return q>=5;
    if(letters==1&&s.Length==1)return q>=3;      // 4t3-style tokens
    if(digits>=1&&s.Length<=8)return q>=2;     // ordinary compact numbers
    return false;
  }
  static List<WordBox> BuildReadingFlow(List<WordBox> src,CancellationToken token){
    // Prefer legible words at overlapping locations.
    var ranked=src.Select(w=>new { W=w, Quality=TextQuality(w.Text) })
      .Where(x=>IsPlausibleText(x.W.Text,x.Quality))
      .OrderByDescending(x=>x.Quality).ThenByDescending(x=>x.W.Text.Length)
      .Select(x=>x.W).ToList();
    var unique=new List<WordBox>();
    foreach(var w in ranked){ token.ThrowIfCancellationRequested(); if(!unique.Any(q=>SpatialMatch(q,w))) unique.Add(w); }
    var lines=new List<List<WordBox>>();
    foreach(var w in unique.OrderBy(w=>w.Rect.Top+w.Rect.Height*.5)){
      double cy=w.Rect.Top+w.Rect.Height*.5;
      var line=lines.FirstOrDefault(g=>Math.Abs((g.Average(q=>q.Rect.Top+q.Rect.Height*.5))-cy)<Math.Max(w.Rect.Height,g.Average(q=>q.Rect.Height))*.60);
      if(line==null){line=new List<WordBox>();lines.Add(line);} line.Add(w);
    }
    // Compete whole OCR lines spatially. A fuller line wins over truncated passes occupying the same band.
    var orderedLines=lines.Select(g=>g.OrderBy(w=>w.Rect.Left).ToList()).ToList();
    var winners=new List<List<WordBox>>();
    foreach(var line in orderedLines.OrderByDescending(LineScore)){
      var box=LineBox(line);
      if(winners.Any(k=>LineOverlap(LineBox(k),box)>.52)) continue;
      winners.Add(line);
    }
    int li=0; var flow=new List<WordBox>();
    foreach(var line in winners.OrderBy(g=>LineBox(g).Top)){
      int wi=0; foreach(var w in line.OrderBy(w=>w.Rect.Left)){w.Line=li;w.Order=wi++;flow.Add(w);} li++;
    }
    return flow;
  }
  void Down(object s,MouseButtonEventArgs e){ Focus(); all=false; start=e.GetPosition(overlay); dragging=true; overlay.CaptureMouse(); Clear(); drag=new Rectangle{Stroke=SystemColors.HighlightBrush,StrokeThickness=1,Fill=new SolidColorBrush(Color.FromArgb(28,0,120,215))}; overlay.Children.Add(drag); Place(drag,new Rect(start,start)); }
  void Move(object s,MouseEventArgs e){ if(!dragging)return; var q=e.GetPosition(overlay); var r=Norm(start,q); Place(drag,r); Select(r); }
  void Up(object s,MouseButtonEventArgs e){ if(!dragging)return; Select(Norm(start,e.GetPosition(overlay))); dragging=false; overlay.ReleaseMouseCapture(); if(drag!=null){overlay.Children.Remove(drag);drag=null;} }
  void Select(Rect r){
    var flow=words; if(flow.Count==0)return;
    int first=-1,last=-1;
    for(int i=0;i<flow.Count;i++) if(r.IntersectsWith(Grow(flow[i].Rect,Math.Max(4,flow[i].Rect.Height*.30),Math.Max(3,flow[i].Rect.Height*.35)))){if(first<0)first=i;last=i;}
    for(int i=0;i<flow.Count;i++){
      var w=flow[i]; bool hit=first>=0 && i>=first && i<=last;
      if(hit&&!w.Selected){w.Selected=true;w.Hi=Box(w.Rect);overlay.Children.Insert(0,w.Hi);}
      else if(!hit&&w.Selected){w.Selected=false;if(w.Hi!=null)overlay.Children.Remove(w.Hi);w.Hi=null;}
    }
  }
  static Rect Grow(Rect r,double x,double y){return new Rect(r.X-x,r.Y-y,r.Width+x*2,r.Height+y*2);}
  Rectangle Box(Rect r){ r=Grow(r,Math.Max(2,r.Height*.08),Math.Max(2,r.Height*.18)); var x=new Rectangle{Fill=new SolidColorBrush(Color.FromArgb(90,0,120,215)),IsHitTestVisible=false}; Place(x,r); return x; }
  void Clear(){ foreach(var w in words){if(w.Hi!=null)overlay.Children.Remove(w.Hi);w.Hi=null;w.Selected=false;} }
  void SelectAll(){
    all=true;
    foreach(var w in words)if(!w.Selected){w.Selected=true;w.Hi=Box(w.Rect);overlay.Children.Insert(0,w.Hi);}
  }
  void OnKey(object s,KeyEventArgs e){
    if(!Keyboard.Modifiers.HasFlag(ModifierKeys.Control))return;
    if(e.Key==Key.A){SelectAll();e.Handled=true;}
    if(e.Key==Key.C){
      var text=string.Join(Environment.NewLine,words.Where(q=>q.Selected).GroupBy(q=>q.Line).Select(g=>string.Join(" ",g.Select(q=>q.Text))));
      if(text.Length>0){Clipboard.SetText(text);e.Handled=true;}
    }
  }
  static Rect Norm(Point a,Point b)=>new Rect(new Point(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y)),new Point(Math.Max(a.X,b.X),Math.Max(a.Y,b.Y)));
  static void Place(FrameworkElement x,Rect r){Canvas.SetLeft(x,r.X);Canvas.SetTop(x,r.Y);x.Width=Math.Max(1,r.Width);x.Height=Math.Max(1,r.Height);}
  public void Dispose(){
    if(disposed)return;disposed=true;cancel.Cancel();
    overlay.MouseLeftButtonDown-=Down;overlay.MouseMove-=Move;overlay.MouseLeftButtonUp-=Up;
    PreviewKeyDown-=OnKey;
    if(overlay.IsMouseCaptured)overlay.ReleaseMouseCapture();
    overlay.Children.Clear();words.Clear();
    Children.Clear(); if(worker==null)cancel.Dispose(); else _=worker.ContinueWith(t=>cancel.Dispose(),TaskScheduler.Default);
  }
  sealed class WordBox{public string Text;public int Line,Order;public Rect Rect;public bool Selected,Refined;public Rectangle Hi;}
}
}