$ErrorActionPreference='Stop';[Console]::OutputEncoding=[Text.Encoding]::UTF8
Add-Type -AssemblyName PresentationFramework,System.Drawing
$pkg=Get-AppxPackage *PaddyXu.QuickLook
[void][Reflection.Assembly]::LoadFrom((Join-Path $pkg.InstallLocation 'Package\QuickLook.Common.dll'))
$d=Join-Path $env:LOCALAPPDATA ('Packages\'+$pkg.PackageFamilyName+'\LocalCache\Roaming\pooi.moe\QuickLook\QuickLook.Plugin\QuickLook.Plugin.LiveText\QuickLook.Plugin.LiveText.dll')
$a=[Reflection.Assembly]::LoadFrom($d);$t=$a.GetType('QuickLook.Plugin.LiveText.LiveTextPanel');$flags=[Reflection.BindingFlags]'Instance,NonPublic'
$im=New-Object Drawing.Bitmap 900,354;$g=[Drawing.Graphics]::FromImage($im);$g.Clear([Drawing.Color]::FromArgb(252,251,248));$g.TextRenderingHint=[Drawing.Text.TextRenderingHint]::AntiAliasGridFit
$black=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(21,35,44));$gray=[Drawing.SolidBrush]::new([Drawing.Color]::FromArgb(80,91,97))
$g.DrawString('ARCHIVE / OBJECT RECORD',[Drawing.Font]::new('Segoe UI',13,[Drawing.FontStyle]::Bold),$gray,42,26)
$g.DrawString('Study in blue',[Drawing.Font]::new('Georgia',36),$black,39,72)
$g.DrawString('Object number 0472',[Drawing.Font]::new('Segoe UI',24),$black,42,159)
$g.DrawString('Medium: ink on paper',[Drawing.Font]::new('Segoe UI',18),$black,42,212)
$g.DrawString('Sample image for OCR demonstration',[Drawing.Font]::new('Segoe UI',12),$gray,42,303)
$m=[IO.MemoryStream]::new();$im.Save($m,[Drawing.Imaging.ImageFormat]::Png);$g.Dispose();$im.Dispose();$black.Dispose();$gray.Dispose();$m.Position=0
$bmp=[Windows.Media.Imaging.BitmapImage]::new();$bmp.BeginInit();$bmp.CacheOption='OnLoad';$bmp.StreamSource=$m;$bmp.EndInit();$bmp.Freeze();$m.Dispose()
$panel=[Activator]::CreateInstance($t,[object[]]@($bmp));[void]$t.GetMethod('Start',$flags).Invoke($panel,@($bmp))
$task=$t.GetField('worker',$flags).GetValue($panel);$sw=[Diagnostics.Stopwatch]::StartNew()
while(!$task.IsCompleted -and $sw.ElapsedMilliseconds -lt 10000){$panel.Dispatcher.Invoke([action]{},[Windows.Threading.DispatcherPriority]::ApplicationIdle);Start-Sleep -Milliseconds 10}
$words=$t.GetField('words',$flags).GetValue($panel);$line=@($words|Where-Object { $_.Rect.Top -gt 150 -and $_.Rect.Top -lt 200 });if(($line.Text -join ' ') -ne 'Object number 0472'){throw "Unexpected OCR: $($line.Text -join ' ')"}
$panel.Measure([Windows.Size]::new(900,354));$panel.Arrange([Windows.Rect]::new(0,0,900,354));$panel.UpdateLayout()
function RenderPanel{
 $panel.UpdateLayout()
 $rt=[Windows.Media.Imaging.RenderTargetBitmap]::new(900,354,96,96,[Windows.Media.PixelFormats]::Pbgra32);$rt.Render($panel)
 $enc=[Windows.Media.Imaging.PngBitmapEncoder]::new();$enc.Frames.Add([Windows.Media.Imaging.BitmapFrame]::Create($rt));$o=[IO.MemoryStream]::new();$enc.Save($o);$b=[Convert]::ToBase64String($o.ToArray());$o.Dispose();return $b
}
$frames=@(RenderPanel);$start=$line[0].Rect.Left-4;$end=$line[-1].Rect.Right+4;$cy=$line[0].Rect.Top+$line[0].Rect.Height/2
foreach($word in $line){$rect=[Windows.Rect]::new($start,$cy-8,$word.Rect.Right-$start,16);[void]$t.GetMethod('Select',$flags).Invoke($panel,@($rect));$frames+=RenderPanel}
$selected=($words|Where-Object Selected|ForEach-Object Text) -join ' ';$panel.Dispose();if($selected -ne 'Object number 0472'){throw "Unexpected selection: $selected"}
$inputData=@{frames=$frames;selected=$selected;start=$start;end=$end;cy=$cy}|ConvertTo-Json -Compress

$env:LIVE_MOTION_PY=@'
import sys, json, base64, io, math
from PIL import Image, ImageDraw, ImageFont
data=json.load(sys.stdin)
images=[Image.open(io.BytesIO(base64.b64decode(v))).convert('RGB') for v in data['frames']]
W,H=780,436
bg='#e9e9e6'; ink='#15232c'; muted='#4a5860'; blue='#1763b4'
def font(n, bold=False):
 return ImageFont.truetype(r'C:\Windows\Fonts\segoe'+('uib' if bold else 'ui')+'.ttf',n)
f14,f15,f17,f20,f23=font(14),font(15),font(17),font(20),font(23,True)
def key(d,x,y,label):
 w=int(d.textlength(label,font=f15))+24
 d.rounded_rectangle((x,y,x+w,y+28),radius=5,fill='#fff',outline='#b5bbbe',width=1)
 d.text((x+12,y+3),label,font=f15,fill=ink)
 return w
def cursor(d,x,y):
 d.polygon([(x,y),(x+3,y+21),(x+9,y+14),(x+15,y+22),(x+19,y+19),(x+12,y+11),(x+21,y+10)],fill='#17252d',outline='white',width=1)
def frame(phase,ratio=0,idx=0):
 out=Image.new('RGB',(W,H),bg);d=ImageDraw.Draw(out)
 d.text((28,18),'LiveText  /  QuickLook',font=f20,fill=ink)
 d.text((W-28,22),'WINDOWS  ·  LOCAL OCR',font=f14,fill=muted,anchor='ra')
 d.line((28,53,W-28,53),fill='#c3c7c8')
 # actual preview panel, composed within a clear demonstration frame
 if phase=='open':
  p=.32+.68*ratio;pw=round(676*p);ph=round(266*p);x=round(390-pw/2);y=round(203-ph/2)
  d.rounded_rectangle((x-1,y-1,x+pw,y+ph),radius=4,fill='white',outline='#a8adb1')
  out.paste(images[0].resize((pw,ph),Image.Resampling.LANCZOS),(x,y))
  if ratio<.1:
   d.text((390,260),'archive-note.png',font=f15,fill=ink,anchor='ma')
  key(d,28,384,'Space');d.text((102,387),'Preview image',font=f17,fill=ink)
 else:
  x,y=52,78;pw,ph=676,266
  d.rounded_rectangle((x-1,y-1,x+pw,y+ph),radius=4,fill='white',outline='#a8adb1')
  out.paste(images[idx].resize((pw,ph),Image.Resampling.LANCZOS),(x,y))
  if phase=='select':
   px=int(x+(data['start']+(data['end']-data['start'])*ratio)*pw/900)
   py=int(y+data['cy']*ph/354)
   cursor(d,px,py+10)
   key(d,28,384,'Drag');d.text((98,387),'Select the words you need',font=f17,fill=ink)
  elif phase=='copy':
   a=key(d,28,384,'Ctrl');b=key(d,28+a+5,384,'C')
   d.text((28+a+b+17,387),'Copy text',font=f17,fill=ink)
   d.rounded_rectangle((342,371,752,420),radius=9,fill='#fff',outline='#b5bbbe')
   d.text((357,378),'TEXT OUTPUT',font=f14,fill=muted)
   d.text((357,396),data['selected'],font=f17,fill=ink)
 return out
seq=[];duration=[]
def add(im,ms):seq.append(im);duration.append(ms)
add(frame('open',0),500)
for j in range(1,9):
 t=j/8;add(frame('open',1-(1-t)**3),65)
add(frame('open',1),350)
for j in range(10):
 t=j/9;add(frame('select',t,round(t*(len(images)-1))),95)
add(frame('select',1,len(images)-1),400)
add(frame('copy',1,len(images)-1),2050)
for j in range(8):
 t=(j+1)/8;add(frame('open',1-t*t),55)
add(frame('open',0),150)
pal=Image.new('RGB',(W,H*3));pal.paste(seq[0],(0,0));pal.paste(seq[15],(0,H));pal.paste(frame('copy',1,len(images)-1),(0,H*2))
pal=pal.quantize(colors=128,method=Image.Quantize.MEDIANCUT)
quant=[i.quantize(palette=pal,dither=Image.Dither.NONE) for i in seq]
o=io.BytesIO();quant[0].save(o,format='GIF',save_all=True,append_images=quant[1:],duration=duration,loop=0,optimize=True,disposal=1)
gif=o.getvalue();check=Image.open(io.BytesIO(gif))
print('CHECK='+str(check.size)+' frames='+str(check.n_frames)+' bytes='+str(len(gif))+' duration='+str(sum(duration)))
print('GIF='+base64.b64encode(gif).decode())
still=io.BytesIO();frame('copy',1,len(images)-1).save(still,format='PNG',optimize=True);print('STILL='+base64.b64encode(still.getvalue()).decode())
sheet=Image.new('RGB',(780,218*2),'white')
for j,im in enumerate([seq[0],seq[9],seq[15],frame('copy',1,len(images)-1)]):sheet.paste(im.resize((390,218),Image.Resampling.LANCZOS),(j%2*390,j//2*218))
q=io.BytesIO();sheet.save(q,format='JPEG',quality=70);print('SHEET='+base64.b64encode(q.getvalue()).decode())
'@
$inputData | python -c "import os;exec(os.environ['LIVE_MOTION_PY'])"