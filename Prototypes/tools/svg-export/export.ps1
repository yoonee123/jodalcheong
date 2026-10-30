<#
.SYNOPSIS
  디자인 시안 HTML 의 화면·상태를 Figma 로 가져와 고칠 수 있는 SVG 한 장(1920×1080 × 배율)으로 뽑는다.

.DESCRIPTION
  1. Microsoft Edge 헤드리스로 시안을 찍기 모드(?shot=<화면>&state=<상태>)로 열고 <html data-ready="1"> 를 기다린다.
     찍기 모드가 없는 시안(T01)은 presets.js 의 함수로 그 상태를 띄운다 (시안 파일은 고치지 않는다).
  2. 그 상태를 1920×1080 PNG 로 찍고(확인용), dom2svg.js 를 넣어 SVG 로 바꾼다 — 글자는 <text>, 상자·선은 벡터, 도트 그림은 PNG <image>.
     시안은 1920×1080 그대로 재고, 좌표·크기·글자 크기·선 굵기·그림자·변환을 모두 -Scale 배율로 곱해 쓴다
     (기본 0.5 → viewBox·크기 960×540, 도트 그림은 320×180 의 3배 — 디자이너 전달용 크기, 루트 CLAUDE.md H6. 1920×1080 은 -Scale 1).
  3. (확인, -NoCheck 로 끈다) SVG 를 같은 글꼴로 다시 그려 찍고, 시안 그림과 나란히·겹침·차이 그림을 만든다.
     배율이 1 이 아니면 시안 그림을 출력 크기로 줄여(정수배는 칸 평균) 같은 크기끼리 비교한다.
  제목 글꼴(티몬 몬소리체)의 family 이름과 글자 목록(cmap)은 Game/Assets/Art/Fonts/font_tmonmonsori.otf 에서 직접 읽는다.
  더 설치하지 않는다 — Windows PowerShell 5.1 (System.Drawing) + Edge 만 쓴다. Edge·그림 코드는 ui-compare/compare.ps1 을 바탕으로 했다.
  이 파일은 UTF-8 BOM 으로 저장한다 (Windows PowerShell 5.1 이 한글을 읽게).

.EXAMPLE
  .\export.ps1                                    # shots.csv 의 전부 → Prototypes/screens/svg/ (960×540)
.EXAMPLE
  .\export.ps1 -Scale 1 -OutDir $env:TEMP\svg1920 # 1920×1080 판 (사용자가 따로 말할 때만)
.EXAMPLE
  .\export.ps1 -Only P02*,T01_testing             # 이름으로 골라서
.EXAMPLE
  .\export.ps1 -Html ..\..\screens\P01-P04_popups.html -Shot P02 -State judged -Name P02_judged
#>
[CmdletBinding()]
param(
  [string]$List = (Join-Path $PSScriptRoot 'shots.csv'),
  [string[]]$Only,
  [string]$Html,
  [string]$Shot,
  [string]$State,
  [string]$Preset,
  [string]$Name,
  [ValidateRange(0.05, 4)][double]$Scale = 0.5,
  [string]$OutDir = (Join-Path $PSScriptRoot '..\..\screens\svg'),
  [string]$CheckDir = (Join-Path $env:TEMP 'svg-export'),
  [switch]$NoCheck,
  [int]$TimeoutSec = 60
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type -AssemblyName System.Web.Extensions

$repo = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '..\..\..')).Path
$screensDir = Join-Path $repo 'Prototypes\screens'
$fontPath = Join-Path $repo 'Game\Assets\Art\Fonts\font_tmonmonsori.otf'
$null = New-Item -ItemType Directory -Force -Path $OutDir
$null = New-Item -ItemType Directory -Force -Path $CheckDir
$OutDir = (Resolve-Path -LiteralPath $OutDir).Path
$utf8 = New-Object System.Text.UTF8Encoding $false
$ser = New-Object System.Web.Script.Serialization.JavaScriptSerializer
$ser.MaxJsonLength = [int]::MaxValue
# 시안은 1920×1080 으로 재고, SVG 는 배율을 곱한 크기로 쓴다
$pageW = 1920; $pageH = 1080
$outW = [int][Math]::Round($pageW * $Scale); $outH = [int][Math]::Round($pageH * $Scale)
$scaleJson = $Scale.ToString('R', [Globalization.CultureInfo]::InvariantCulture)

# ---------- 그림·글꼴 다루기 (C#) ----------
# 같은 PowerShell 창에 예전 판 C# 코드가 올라 있으면 다시 올릴 수 없다 (Add-Type 은 한 번뿐)
$oldType = 'SvgExport.Img' -as [type]
if ($oldType -and -not $oldType.GetMethod('Shrink')) { throw '이 PowerShell 창에는 예전 판 도구의 C# 코드가 올라 있다 — 새 PowerShell 창에서 다시 실행한다.' }
if (-not $oldType) {
  Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace SvgExport {
  public static class Img {
    public static Bitmap Load(string path) {
      using (var src = new Bitmap(path)) {
        var dst = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(dst)) g.DrawImageUnscaled(src, 0, 0);
        return dst;
      }
    }

    // w×h 로 줄인다: 정수배면 칸 평균(같은 색 도트 칸은 색 그대로), 아니면 GDI+ 고품질 bicubic
    public static Bitmap Shrink(Bitmap a, int w, int h) {
      if (a.Width == w && a.Height == h) return (Bitmap)a.Clone();
      var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
      if (a.Width % w == 0 && a.Height % h == 0) {
        int fx = a.Width / w, fy = a.Height / h, cnt = fx * fy;
        var da = a.LockBits(new Rectangle(0, 0, a.Width, a.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        int sa = da.Stride; var pa = new byte[sa * a.Height];
        Marshal.Copy(da.Scan0, pa, 0, pa.Length); a.UnlockBits(da);
        var dd = dst.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        int so = dd.Stride; var po = new byte[so * h];
        for (int y = 0; y < h; y++)
          for (int x = 0; x < w; x++)
            for (int c = 0; c < 4; c++) {
              int sum = 0;
              for (int j = 0; j < fy; j++) for (int i = 0; i < fx; i++) sum += pa[(y * fy + j) * sa + (x * fx + i) * 4 + c];
              po[y * so + x * 4 + c] = (byte)((sum + cnt / 2) / cnt);
            }
        Marshal.Copy(po, 0, dd.Scan0, po.Length); dst.UnlockBits(dd);
        return dst;
      }
      using (var g = Graphics.FromImage(dst))
      using (var attr = new ImageAttributes()) {
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        attr.SetWrapMode(WrapMode.TileFlipXY);
        g.DrawImage(a, new Rectangle(0, 0, w, h), 0, 0, a.Width, a.Height, GraphicsUnit.Pixel, attr);
      }
      return dst;
    }

    // 왼쪽 a · 오른쪽 b, 아래 48px 이름 띠
    public static Bitmap Side(Bitmap a, Bitmap b, string leftLabel, string rightLabel) {
      int w = a.Width, h = a.Height, strip = 48;
      var dst = new Bitmap(w * 2, h + strip, PixelFormat.Format32bppArgb);
      using (var g = Graphics.FromImage(dst)) {
        g.Clear(Color.FromArgb(20, 24, 33));
        g.DrawImageUnscaled(a, 0, 0);
        g.DrawImageUnscaled(b, w, 0);
        using (var sep = new SolidBrush(Color.FromArgb(255, 0, 200))) g.FillRectangle(sep, w - 1, h, 2, strip);
        using (var font = new Font("Malgun Gothic", 22, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var ink = new SolidBrush(Color.FromArgb(242, 201, 76))) {
          g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
          g.DrawString(leftLabel, font, ink, 16, h + 10);
          g.DrawString(rightLabel, font, ink, w + 16, h + 10);
        }
      }
      return dst;
    }

    // a 위에 b 를 50% 로
    public static Bitmap Overlay(Bitmap a, Bitmap b) {
      var dst = new Bitmap(a.Width, a.Height, PixelFormat.Format32bppArgb);
      using (var g = Graphics.FromImage(dst))
      using (var attr = new ImageAttributes()) {
        g.DrawImageUnscaled(a, 0, 0);
        var cm = new ColorMatrix(); cm.Matrix33 = 0.5f;
        attr.SetColorMatrix(cm);
        g.DrawImage(b, new Rectangle(0, 0, a.Width, a.Height), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, attr);
      }
      return dst;
    }

    // 같은 곳은 어둡게, 채널 차이가 threshold 를 넘는 곳은 밝게. ratio = 다른 픽셀 비율
    public static Bitmap Diff(Bitmap a, Bitmap b, int threshold, out double ratio) {
      int w = a.Width, h = a.Height;
      var rect = new Rectangle(0, 0, w, h);
      var da = a.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
      var db = b.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
      var pa = new byte[da.Stride * h]; var pb = new byte[db.Stride * h];
      Marshal.Copy(da.Scan0, pa, 0, pa.Length); Marshal.Copy(db.Scan0, pb, 0, pb.Length);
      a.UnlockBits(da); b.UnlockBits(db);
      var po = new byte[pa.Length];
      long differ = 0;
      for (int i = 0; i < pa.Length; i += 4) {
        int d = Math.Max(Math.Abs(pa[i] - pb[i]), Math.Max(Math.Abs(pa[i + 1] - pb[i + 1]), Math.Abs(pa[i + 2] - pb[i + 2])));
        if (d > threshold) {
          differ++;
          int v = Math.Min(255, 96 + d * 2);
          po[i] = (byte)Math.Min(255, 40 + d); po[i + 1] = (byte)v; po[i + 2] = (byte)v;
        } else {
          byte gray = (byte)((pa[i] * 0.11 + pa[i + 1] * 0.59 + pa[i + 2] * 0.30) * 0.22);
          po[i] = gray; po[i + 1] = gray; po[i + 2] = gray;
        }
        po[i + 3] = 255;
      }
      ratio = (double)differ / (w * h);
      var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
      var dd = dst.LockBits(rect, ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
      Marshal.Copy(po, 0, dd.Scan0, po.Length);
      dst.UnlockBits(dd);
      return dst;
    }
  }

  // OpenType 글꼴의 이름(name 표)과 글자 목록(cmap 표)
  public class FontInfo {
    public string Family = "", FamilyKo = "", Style = "", Full = "", PostScript = "";
    public int Weight = 400;
    public List<int[]> Ranges = new List<int[]>();
    static int U16(byte[] b, int o) { return (b[o] << 8) | b[o + 1]; }
    static long U32(byte[] b, int o) { return ((long)b[o] << 24) | ((long)b[o + 1] << 16) | ((long)b[o + 2] << 8) | b[o + 3]; }
    static string Get(Dictionary<int, string> d, int k) { string s; return d.TryGetValue(k, out s) ? s : null; }

    public static FontInfo Read(string path) {
      var b = File.ReadAllBytes(path);
      var fi = new FontInfo();
      int tables = U16(b, 4), name = -1, cmap = -1, os2 = -1;
      for (int i = 0; i < tables; i++) {
        int r = 12 + i * 16;
        string tag = Encoding.ASCII.GetString(b, r, 4);
        int off = (int)U32(b, r + 8);
        if (tag == "name") name = off; else if (tag == "cmap") cmap = off; else if (tag == "OS/2") os2 = off;
      }
      if (os2 >= 0) fi.Weight = U16(b, os2 + 4);   // usWeightClass
      if (name >= 0) {
        int count = U16(b, name + 2), strings = name + U16(b, name + 4);
        var en = new Dictionary<int, string>(); var ko = new Dictionary<int, string>();
        for (int i = 0; i < count; i++) {
          int r = name + 6 + i * 12;
          int pid = U16(b, r), eid = U16(b, r + 2), lid = U16(b, r + 4), nid = U16(b, r + 6), ln = U16(b, r + 8), of = U16(b, r + 10);
          string s;
          if (pid == 3 || pid == 0) s = Encoding.BigEndianUnicode.GetString(b, strings + of, ln);
          else if (pid == 1 && eid == 0) s = Encoding.ASCII.GetString(b, strings + of, ln);
          else continue;
          bool isKo = (pid == 3 && lid == 0x412) || (pid == 1 && lid == 23);
          bool isEn = (pid == 3 && lid == 0x409) || (pid == 1 && lid == 0);
          if (isKo && !ko.ContainsKey(nid)) ko[nid] = s;
          if (isEn && (!en.ContainsKey(nid) || pid == 3)) en[nid] = s;
        }
        fi.Family = Get(en, 16) ?? Get(en, 1) ?? Get(ko, 16) ?? Get(ko, 1) ?? "";
        fi.FamilyKo = Get(ko, 16) ?? Get(ko, 1) ?? "";
        fi.Style = Get(en, 17) ?? Get(en, 2) ?? "";
        fi.Full = Get(en, 4) ?? "";
        fi.PostScript = Get(en, 6) ?? "";
      }
      if (cmap >= 0) {
        int n = U16(b, cmap + 2), best = -1, bestFmt = 0;
        for (int i = 0; i < n; i++) {
          int r = cmap + 4 + i * 8;
          int pid = U16(b, r), eid = U16(b, r + 2), off = cmap + (int)U32(b, r + 4), fmt = U16(b, off);
          if (fmt == 12 && ((pid == 3 && eid == 10) || pid == 0)) { best = off; bestFmt = 12; }
          else if (fmt == 4 && bestFmt != 12 && ((pid == 3 && eid == 1) || pid == 0)) { best = off; bestFmt = 4; }
        }
        if (bestFmt == 12) {
          long groups = U32(b, best + 12);
          for (long g = 0; g < groups; g++) { int r = best + 16 + (int)g * 12; fi.Ranges.Add(new[] { (int)U32(b, r), (int)U32(b, r + 4) }); }
        } else if (bestFmt == 4) {
          var codes = new List<int>();
          int seg2 = U16(b, best + 6), ends = best + 14, starts = ends + seg2 + 2, deltas = starts + seg2, ros = deltas + seg2;
          for (int s = 0; s < seg2 / 2; s++) {
            int e = U16(b, ends + s * 2), st = U16(b, starts + s * 2), d = U16(b, deltas + s * 2), ro = U16(b, ros + s * 2);
            if (st == 0xFFFF) continue;
            for (int c = st; c <= e; c++) {
              int gid;
              if (ro == 0) gid = (c + d) & 0xFFFF;
              else { int g = U16(b, ros + s * 2 + ro + 2 * (c - st)); gid = g == 0 ? 0 : (g + d) & 0xFFFF; }
              if (gid != 0) codes.Add(c);
            }
          }
          for (int i = 0; i < codes.Count;) {
            int j = i; while (j + 1 < codes.Count && codes[j + 1] == codes[j] + 1) j++;
            fi.Ranges.Add(new[] { codes[i], codes[j] }); i = j + 1;
          }
        }
      }
      return fi;
    }

    public string RangesJson() {
      var sb = new StringBuilder("[");
      for (int i = 0; i < Ranges.Count; i++) { if (i > 0) sb.Append(','); sb.Append('[').Append(Ranges[i][0]).Append(',').Append(Ranges[i][1]).Append(']'); }
      return sb.Append(']').ToString();
    }
  }
}
'@
}

# ---------- 뽑을 목록 ----------
if ($Html) {
  if (-not $Name) { $Name = ($(if ($Shot) { $Shot.ToUpperInvariant() } else { [IO.Path]::GetFileNameWithoutExtension($Html) })) + $(if ($State) { '_' + $State.ToLowerInvariant() } else { '' }) }
  $entries = @([pscustomobject]@{ name = $Name; html = (Resolve-Path -LiteralPath $Html).Path; shot = $Shot; state = $State; preset = $Preset; screen = $Name; label = '' })
} else {
  $entries = @(Import-Csv -LiteralPath $List -Encoding UTF8)
  if ($Only) { $entries = @($entries | Where-Object { $n = $_.name; @($Only | Where-Object { $n -like $_ }).Count -gt 0 }) }
}
if (-not $entries.Count) { throw '뽑을 화면이 없다 (-Only 이름을 확인).' }
foreach ($e in $entries) { if ($e.name -notmatch '^[A-Za-z0-9_-]+$') { throw "파일 이름에는 영문·숫자·하이픈·밑줄만: $($e.name)" } }
# -Scale 을 주지 않았는데 덮어쓸 파일의 크기가 다르면 멈춘다 (기본 배율로 다른 크기 판을 모르고 덮지 않게)
if (-not $PSBoundParameters.ContainsKey('Scale')) {
  foreach ($e in $entries) {
    $old = Join-Path $OutDir "$($e.name).svg"
    if (-not (Test-Path -LiteralPath $old)) { continue }
    $head = ''
    $sr = New-Object IO.StreamReader $old
    try { $buf = New-Object char[] 600; $head = New-Object string ($buf, 0, $sr.Read($buf, 0, 600)) } finally { $sr.Dispose() }
    $m = [regex]::Match($head, '<svg[^>]*\swidth="([\d.]+)"')
    if ($m.Success -and [double]$m.Groups[1].Value -ne $outW) {
      throw ("{0} 은(는) 너비 {1} 판이다 — 같은 크기로 다시 뽑으려면 -Scale {2} 를, 크기를 바꾸려면 -Scale 을 직접 준다." -f $old, $m.Groups[1].Value, ([double]$m.Groups[1].Value / $pageW).ToString([Globalization.CultureInfo]::InvariantCulture))
    }
  }
}

# ---------- 제목 글꼴 ----------
$font = [SvgExport.FontInfo]::Read($fontPath)
if (-not $font.Family) { throw "제목 글꼴 이름을 읽지 못했다: $fontPath" }
Write-Output ("제목 글꼴: family '{0}' (한국어 '{1}') · 스타일 '{2}' · 굵기 {3} · PostScript '{4}' · 글자 구간 {5}개" -f $font.Family, $font.FamilyKo, $font.Style, $font.Weight, $font.PostScript, $font.Ranges.Count)
$titleFamily = $font.Family

# ---------- Edge 헤드리스 + DevTools 프로토콜 (웹소켓) ----------
function Find-Edge {
  $candidates = @(
    (Join-Path ${env:ProgramFiles(x86)} 'Microsoft\Edge\Application\msedge.exe'),
    (Join-Path $env:ProgramFiles 'Microsoft\Edge\Application\msedge.exe'),
    (Join-Path $env:LOCALAPPDATA 'Microsoft\Edge\Application\msedge.exe')
  )
  foreach ($c in $candidates) { if ($c -and (Test-Path -LiteralPath $c)) { return $c } }
  $reg = Get-ItemProperty -Path 'HKLM:\SOFTWARE\Microsoft\Windows\CurrentVersion\App Paths\msedge.exe' -ErrorAction SilentlyContinue
  if ($reg -and (Test-Path -LiteralPath $reg.'(default)')) { return $reg.'(default)' }
  throw 'Microsoft Edge (msedge.exe) 를 찾지 못했다.'
}

$script:cdpId = 0
$script:pageErrors = New-Object System.Collections.Generic.List[string]

function Receive-Cdp($ws) {
  $buf = New-Object byte[] 1048576
  $ms = New-Object System.IO.MemoryStream
  $cts = New-Object System.Threading.CancellationTokenSource ([TimeSpan]::FromSeconds($TimeoutSec))
  do {
    $r = $ws.ReceiveAsync([ArraySegment[byte]]::new($buf), $cts.Token).GetAwaiter().GetResult()
    $ms.Write($buf, 0, $r.Count)
  } while (-not $r.EndOfMessage)
  return [Text.Encoding]::UTF8.GetString($ms.ToArray())
}

function Invoke-Cdp($ws, [string]$method, [hashtable]$params = @{}) {
  $script:cdpId++
  $id = $script:cdpId
  $json = @{ id = $id; method = $method; params = $params } | ConvertTo-Json -Compress -Depth 8
  $bytes = [Text.Encoding]::UTF8.GetBytes($json)
  $null = $ws.SendAsync([ArraySegment[byte]]::new($bytes), [Net.WebSockets.WebSocketMessageType]::Text, $true, [Threading.CancellationToken]::None).GetAwaiter().GetResult()
  while ($true) {
    $text = Receive-Cdp $ws
    if ($text -match ('^\{"id":' + $id + '[,}]')) {
      if ($text -match '^\{"id":\d+,"error"') { throw "DevTools 오류 ($method): $($text.Substring(0, [Math]::Min(400, $text.Length)))" }
      return $text
    }
    if ($text.StartsWith('{"method":"Runtime.exceptionThrown"')) {
      $ev = $ser.DeserializeObject($text)
      $d = $ev['params']['exceptionDetails']
      $script:pageErrors.Add($(if ($d['exception'] -and $d['exception']['description']) { $d['exception']['description'] } else { $d['text'] }))
    }
  }
}

function Invoke-Js($ws, [string]$expr, [switch]$Await) {
  $raw = Invoke-Cdp $ws 'Runtime.evaluate' @{ expression = $expr; returnByValue = $true; awaitPromise = [bool]$Await }
  $res = $ser.DeserializeObject($raw)['result']
  if ($res.ContainsKey('exceptionDetails')) {
    $d = $res['exceptionDetails']
    $msg = if ($d['exception'] -and $d['exception']['description']) { $d['exception']['description'] } else { $d['text'] }
    throw "페이지 JS 오류: $msg"
  }
  return $res['result']['value']
}

function Open-Page($ws, [string]$url) {
  $null = Invoke-Cdp $ws 'Page.navigate' @{ url = $url }
  $deadline = (Get-Date).AddSeconds($TimeoutSec)
  while ((Invoke-Js $ws 'document.readyState') -ne 'complete') {
    if ((Get-Date) -gt $deadline) { throw "페이지가 $TimeoutSec 초 안에 열리지 않았다: $url" }
    Start-Sleep -Milliseconds 150
  }
}

function Wait-Flag($ws, [string]$what) {
  $deadline = (Get-Date).AddSeconds($TimeoutSec)
  while ($true) {
    $flag = Invoke-Js $ws "(document.documentElement.dataset.shotError ? 'error' : document.documentElement.dataset.ready || '')"
    if ($flag -eq '1') { return }
    if ($flag -eq 'error') { throw "찍기 모드 오류: $(Invoke-Js $ws 'document.documentElement.dataset.shotError') — 화면·상태 id 는 시안 파일 맨 위 주석에 있다." }
    if ((Get-Date) -gt $deadline) { throw "$what 이(가) $TimeoutSec 초 안에 data-ready 를 붙이지 않았다 (글꼴을 못 받았거나 찍기 모드가 없는 파일)." }
    Start-Sleep -Milliseconds 200
  }
}

function Set-Viewport($ws, [int]$w, [int]$h) {
  $null = Invoke-Cdp $ws 'Emulation.setDeviceMetricsOverride' @{ width = $w; height = $h; deviceScaleFactor = 1; mobile = $false }
}

function Save-Shot($ws, [string]$png) {
  $res = Invoke-Cdp $ws 'Page.captureScreenshot' @{ format = 'png'; fromSurface = $true }
  $m = [regex]::Match($res, '"data":"([^"]+)"')
  if (-not $m.Success) { throw '스크린샷을 받지 못했다.' }
  [IO.File]::WriteAllBytes($png, [Convert]::FromBase64String($m.Groups[1].Value))
}

$dom2svg = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'dom2svg.js'), $utf8)
$presets = [IO.File]::ReadAllText((Join-Path $PSScriptRoot 'presets.js'), $utf8)
$familyJson = ($titleFamily | ConvertTo-Json)
$optsBase = '{"width":' + $pageW + ',"height":' + $pageH + ',"scale":' + $scaleJson + ',"familyMap":{"TmonMonsori":' + $familyJson + '},"weights":{"TmonMonsori":' + $font.Weight + '},"cmaps":{"TmonMonsori":' + $font.RangesJson() + '}'
$fontUrl = ([Uri]$fontPath).AbsoluteUri

# SVG 를 시안과 같은 글꼴로 다시 그리는 확인 쪽 (구글 글꼴 + 로컬 제목 글꼴)
function New-CheckPage([string]$svgText, [string]$path) {
  $body = $svgText -replace '^<\?xml[^>]*\?>\s*', ''
  $page = @"
<!doctype html>
<html><head><meta charset="utf-8"><title>SVG check</title>
<link rel="stylesheet" href="https://fonts.googleapis.com/css2?family=Do+Hyeon&family=DotGothic16&family=IBM+Plex+Sans+KR:wght@400;500;700&display=swap">
<style>@font-face { font-family: "$titleFamily"; font-weight: $($font.Weight); src: url("$fontUrl") format("opentype"); } html, body { margin: 0; background: #000; overflow: hidden; } svg { display: block; }</style>
</head><body>
$body
<script>
(async () => {
  const all = document.querySelector('svg').textContent;
  const faces = ['26px "IBM Plex Sans KR"', '500 26px "IBM Plex Sans KR"', '700 26px "IBM Plex Sans KR"', '28px DotGothic16', '46px "Do Hyeon"', '$($font.Weight) 46px "$titleFamily"'];
  await Promise.all(faces.map((f) => document.fonts.load(f, all).catch(() => null)));
  await document.fonts.ready;
  requestAnimationFrame(() => requestAnimationFrame(async () => { await document.fonts.ready; document.documentElement.dataset.ready = '1'; }));
})();
</script>
</body></html>
"@
  [IO.File]::WriteAllText($path, $page, $utf8)
}

$edge = Find-Edge
$profileDir = Join-Path $CheckDir 'edge-profile'   # 매번 같은 임시 프로필 (구글 글꼴 캐시를 다시 쓴다)
$null = New-Item -ItemType Directory -Force -Path $profileDir
$portFile = Join-Path $profileDir 'DevToolsActivePort'
if (Test-Path -LiteralPath $portFile) { Remove-Item -LiteralPath $portFile -Force }
# --allow-file-access-from-files: file 주소의 시안이 저장소의 제목 글꼴(상대 경로)을 읽게 한다. 이 임시 프로필에서만 쓴다
$edgeArgs = @('--headless=new', '--disable-gpu', '--hide-scrollbars', '--mute-audio', '--no-first-run', '--no-default-browser-check',
  '--disable-extensions', '--allow-file-access-from-files', '--force-device-scale-factor=1', '--window-size=1920,1080',
  '--remote-debugging-port=0', ('"--user-data-dir={0}"' -f $profileDir), 'about:blank')
$proc = Start-Process -FilePath $edge -ArgumentList $edgeArgs -PassThru -WindowStyle Hidden
$ws = $null
$summary = New-Object System.Collections.Generic.List[object]
try {
  $deadline = (Get-Date).AddSeconds(20)
  while (-not (Test-Path -LiteralPath $portFile)) {
    if ((Get-Date) -gt $deadline) { throw 'Edge 헤드리스가 DevTools 포트를 열지 않았다.' }
    Start-Sleep -Milliseconds 150
  }
  Start-Sleep -Milliseconds 150
  $port = (Get-Content -LiteralPath $portFile -TotalCount 1).Trim()
  $target = Invoke-RestMethod -Uri "http://127.0.0.1:$port/json/list" -UseBasicParsing | ForEach-Object { $_ } | Where-Object { $_.type -eq 'page' } | Select-Object -First 1
  if (-not $target) { throw 'Edge 에 열린 페이지가 없다.' }
  $ws = New-Object System.Net.WebSockets.ClientWebSocket
  $null = $ws.ConnectAsync([Uri]$target.webSocketDebuggerUrl, [Threading.CancellationToken]::None).GetAwaiter().GetResult()
  Set-Viewport $ws $pageW $pageH
  $null = Invoke-Cdp $ws 'Runtime.enable'
  $null = Invoke-Cdp $ws 'Page.enable'
  Write-Output ("SVG 크기: {0}×{1} (배율 {2})" -f $outW, $outH, $scaleJson)

  foreach ($e in $entries) {
    $script:pageErrors.Clear()
    if ($Scale -ne 1) { Set-Viewport $ws $pageW $pageH }   # 앞 화면의 확인 쪽이 출력 크기로 바꿔 두었다
    $htmlPath = if ([IO.Path]::IsPathRooted($e.html)) { $e.html } else { Join-Path $screensDir $e.html }
    $url = ([Uri]$htmlPath).AbsoluteUri
    if ($e.shot) { $url += '?shot=' + [Uri]::EscapeDataString($e.shot) + $(if ($e.state) { '&state=' + [Uri]::EscapeDataString($e.state) } else { '' }) }

    # 1. 시안을 그 상태로
    Open-Page $ws $url
    $note = ''
    if ($e.shot) { Wait-Flag $ws $e.name }
    if ($e.preset) {
      $p = $e.preset.Split(':')
      $null = Invoke-Js $ws $presets
      $note = Invoke-Js $ws ("window.__svgPresets[{0}]({1})" -f ($p[0] | ConvertTo-Json), ($(if ($p.Count -gt 1) { $p[1] } else { '' }) | ConvertTo-Json)) -Await
    }
    $titleUsed = Invoke-Js $ws "document.documentElement.dataset.titleFont || ''"
    $htmlPng = Join-Path $CheckDir "$($e.name)_html.png"
    Save-Shot $ws $htmlPng

    # 2. SVG 로
    $null = Invoke-Js $ws $dom2svg
    $title = ("{0} · {1}" -f $e.screen, $e.label).Trim(' ', '·')
    $opts = $optsBase + ',"title":' + ($title | ConvertTo-Json) + '}'
    $res = $ser.DeserializeObject((Invoke-Js $ws "JSON.stringify(window.__dom2svg.run($opts))"))
    $svgPath = Join-Path $OutDir "$($e.name).svg"
    [IO.File]::WriteAllText($svgPath, $res['svg'], $utf8)
    $kb = [Math]::Round((Get-Item -LiteralPath $svgPath).Length / 1024)
    $st = $res['stats']
    $fo = ([regex]::Matches($res['svg'], '<foreignObject')).Count
    $line = "{0}: {1} KB · 글자 {2} · 사각형 {3} · 모양 {4} · 선 {5} · 그림 {6} · 묶음 {7}" -f $e.name, $kb, $st['text'], $st['rect'], $st['path'], $st['line'], $st['image'], $st['group']
    if ($fo) { $line += " · foreignObject $fo (!)" }
    if ($kb -gt 2048) { $line += ' · 2MB 넘음 (!)' }
    if ($e.shot -and $titleUsed -ne 'TmonMonsori') { $line += " · 제목 글꼴 $titleUsed (!)" }
    if ($note) { $line += " · $note" }
    Write-Output $line
    if ($res['warnings'].Count) { Write-Output ('  경고: ' + ($res['warnings'] -join ' | ')) }
    Write-Output ('  글꼴: ' + ($res['fonts'] -join ' · '))
    if ($script:pageErrors.Count) { Write-Output ('  페이지 오류: ' + ($script:pageErrors -join ' | ')) }

    # 3. 확인: SVG 를 다시 그려 시안과 비교
    $ratio = $null
    if (-not $NoCheck) {
      $checkHtml = Join-Path $CheckDir "$($e.name)_check.html"
      New-CheckPage $res['svg'] $checkHtml
      if ($Scale -ne 1) { Set-Viewport $ws $outW $outH }   # SVG 를 제 크기로 그려 그 크기로 찍는다
      Open-Page $ws ([Uri]$checkHtml).AbsoluteUri
      Wait-Flag $ws "$($e.name) 확인 쪽"
      $svgPng = Join-Path $CheckDir "$($e.name)_svg.png"
      Save-Shot $ws $svgPng
      $a = [SvgExport.Img]::Load($htmlPng); $b = [SvgExport.Img]::Load($svgPng)
      $leftLabel = "◀ 시안  $($e.name)"
      if ($a.Width -ne $outW -or $a.Height -ne $outH) {
        # 시안 그림(1920×1080)을 출력 크기로 줄여 같은 크기끼리 비교한다. 줄인 것을 _html.png 로 남긴다
        $small = [SvgExport.Img]::Shrink($a, $outW, $outH); $a.Dispose(); $a = $small
        $a.Save($htmlPng, [Drawing.Imaging.ImageFormat]::Png)
        $leftLabel = "◀ 시안 (${outW}×${outH} 로 줄임)  $($e.name)"
      }
      $side = [SvgExport.Img]::Side($a, $b, $leftLabel, "SVG 다시 그림 ▶")
      $side.Save((Join-Path $CheckDir "$($e.name)_side.png"), [Drawing.Imaging.ImageFormat]::Png)
      $over = [SvgExport.Img]::Overlay($a, $b)
      $over.Save((Join-Path $CheckDir "$($e.name)_overlay.png"), [Drawing.Imaging.ImageFormat]::Png)
      $ratio = 0.0
      $diff = [SvgExport.Img]::Diff($a, $b, 32, [ref]$ratio)
      $diff.Save((Join-Path $CheckDir "$($e.name)_diff.png"), [Drawing.Imaging.ImageFormat]::Png)
      foreach ($img in @($a, $b, $side, $over, $diff)) { $img.Dispose() }
      Write-Output ("  확인: 다른 픽셀 {0:P2} · {1}" -f $ratio, (Join-Path $CheckDir "$($e.name)_diff.png"))
    }
    $summary.Add([pscustomobject]@{ name = $e.name; kb = $kb; text = $st['text']; image = $st['image']; diff = $(if ($null -ne $ratio) { [Math]::Round($ratio * 100, 2) } else { '' }); warnings = ($res['warnings'] -join ' | ') })
  }
} finally {
  if ($ws) { try { $null = Invoke-Cdp $ws 'Browser.close' } catch { } ; $ws.Dispose() }
  if (-not $proc.WaitForExit(5000)) { Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue }
}
$summary | Export-Csv -LiteralPath (Join-Path $CheckDir 'summary.csv') -NoTypeInformation -Encoding UTF8
Write-Output ("끝: SVG {0}장 ({3}×{4}) → {1} · 확인 그림 → {2}" -f $summary.Count, $OutDir, $CheckDir, $outW, $outH)
