<#
.SYNOPSIS
  시안 HTML 의 찍기 모드와 게임 캡처를 같은 1920×1080 으로 맞춰 나란히·겹침·차이 그림을 만든다 (T-043).

.DESCRIPTION
  1. Microsoft Edge 헤드리스로 시안을 ?shot=<화면>&state=<상태> 로 열고, <html data-ready="1"> 를 기다려 1920×1080 PNG 로 찍는다.
     로컬 제목 글꼴(티몬 몬소리체)이 실제로 쓰였는지, 역할 클래스(.t-*) 없는 글자가 있는지, 페이지 오류가 있는지 함께 적는다.
  2. 게임 캡처를 1920×1080 으로 맞춘다. 16:9 가 아니면 멈춘다.
  3. 그림 셋을 만든다: <화면>[_<상태>]_side.png (왼쪽 시안 · 오른쪽 게임), _overlay.png (게임을 50% 로 겹침), _diff.png (다른 곳만 밝게).
  더 설치하지 않는다 — Windows PowerShell 5.1 (System.Drawing) + Edge 만 쓴다.
  이 파일은 UTF-8 BOM 으로 저장한다 (Windows PowerShell 5.1 이 한글을 읽게).

.EXAMPLE
  .\compare.ps1 -Html ..\..\screens\P01-P04_popups.html -Shot P02 -State after-pick -Unity C:\caps\p02.png
.EXAMPLE
  .\compare.ps1 -Html ..\..\screens\R01_office.html -Shot R01 -HtmlOnly
#>
[CmdletBinding()]
param(
  [Parameter(Mandatory = $true)][string]$Html,
  [Parameter(Mandatory = $true)][string]$Shot,
  [string]$State,
  [string]$Unity,
  [string]$Out = (Join-Path $env:TEMP 'ui-compare'),
  [switch]$HtmlOnly,
  [int]$TimeoutSec = 60
)

$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing

if (-not $HtmlOnly -and -not $Unity) { throw '-Unity <게임 캡처 png> 가 필요하다 (시안만 찍으려면 -HtmlOnly).' }
$htmlPath = (Resolve-Path -LiteralPath $Html).Path
if ($Unity) { $unityPath = (Resolve-Path -LiteralPath $Unity).Path }
$null = New-Item -ItemType Directory -Force -Path $Out
$base = $Shot.ToUpperInvariant() + $(if ($State) { '_' + $State.ToLowerInvariant() } else { '' })

# ---------- 그림 다루기 (C#: 픽셀 단위 차이는 PowerShell 반복으로는 너무 느리다) ----------
if (-not ('UiCompare.Img' -as [type])) {
  Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace UiCompare {
  public static class Img {
    public static Bitmap Load(string path) {
      using (var src = new Bitmap(path)) return Fit(src, src.Width, src.Height);
    }

    // 크기를 맞춘다. 정수배면 도트가 번지지 않게 가장 가까운 픽셀로, 아니면 부드럽게
    public static Bitmap Fit(Bitmap src, int w, int h) {
      var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
      using (var g = Graphics.FromImage(dst)) {
        bool whole = (w % src.Width == 0 && h % src.Height == 0) || (src.Width % w == 0 && src.Height % h == 0);
        g.InterpolationMode = whole ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.DrawImage(src, new Rectangle(0, 0, w, h));
      }
      return dst;
    }

    // 왼쪽 a · 오른쪽 b, 아래 48px 이름 띠 (그림 좌표는 띠 위 0~1079 그대로)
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

    // 같은 곳은 어둡게(시안을 흐리게 깔아 자리를 알 수 있게), 채널 차이가 threshold 를 넘는 곳은 밝게. ratio = 다른 픽셀 비율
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
          po[i] = (byte)Math.Min(255, 40 + d); po[i + 1] = (byte)v; po[i + 2] = (byte)v;   // BGR: 밝은 노랑~흰색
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
}
'@
}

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

function Receive-Cdp($ws, [int]$timeoutSec) {
  $buf = New-Object byte[] 1048576
  $ms = New-Object System.IO.MemoryStream
  $cts = New-Object System.Threading.CancellationTokenSource ([TimeSpan]::FromSeconds($timeoutSec))
  do {
    $r = $ws.ReceiveAsync([ArraySegment[byte]]::new($buf), $cts.Token).GetAwaiter().GetResult()
    $ms.Write($buf, 0, $r.Count)
  } while (-not $r.EndOfMessage)
  return [Text.Encoding]::UTF8.GetString($ms.ToArray())
}

# 명령 하나를 보내고 같은 id 의 응답 원문(JSON 문자열)을 돌려준다. 사이에 오는 이벤트 중 페이지 오류는 모아 둔다
function Invoke-Cdp($ws, [string]$method, [hashtable]$params = @{}) {
  $script:cdpId++
  $id = $script:cdpId
  $json = @{ id = $id; method = $method; params = $params } | ConvertTo-Json -Compress -Depth 8
  $bytes = [Text.Encoding]::UTF8.GetBytes($json)
  $null = $ws.SendAsync([ArraySegment[byte]]::new($bytes), [Net.WebSockets.WebSocketMessageType]::Text, $true, [Threading.CancellationToken]::None).GetAwaiter().GetResult()
  while ($true) {
    $text = Receive-Cdp $ws $TimeoutSec
    if ($text -match ('^\{"id":' + $id + '[,}]')) {
      if ($text -match '^\{"id":\d+,"error"') { throw "DevTools 오류 ($method): $text" }
      return $text
    }
    if ($text.StartsWith('{"method":"Runtime.exceptionThrown"')) {
      $ev = $text | ConvertFrom-Json
      $d = $ev.params.exceptionDetails
      $script:pageErrors.Add($(if ($d.exception.description) { $d.exception.description } else { $d.text }))
    }
  }
}

function Invoke-Js($ws, [string]$expr) {
  $res = (Invoke-Cdp $ws 'Runtime.evaluate' @{ expression = $expr; returnByValue = $true }) | ConvertFrom-Json
  return $res.result.result.value
}

# 시안 점검 (시안 보기 도구 제외)
#   unroled  : 화면에 보이는 글자 중 역할 클래스(.t-*) 안에 있지 않은 것
#   overflow : 글자가 제 칸 폭·높이를 넘친 역할 요소 (넘침·잘림)
#   scrolled : 내용이 길어 넘겨 읽어야 하는 칸과 그 길이
$infoJs = @'
(() => {
  const r = document.documentElement;
  const roles = '.t-hero,.t-title,.t-heading,.t-label,.t-body,.t-body-strong,.t-caption,.t-caption-strong,.t-number,.t-number-lg,.t-code';
  const out = { title: r.dataset.titleFont || '', error: r.dataset.shotError || '', w: innerWidth, h: innerHeight, unroled: [], overflow: [], scrolled: [] };
  const shown = (el) => el.getClientRects().length && !el.closest('.tool');
  const name = (el) => (el.id ? '#' + el.id : [el.tagName.toLowerCase(), ...el.classList].join('.')) + ' "' + el.textContent.trim().slice(0, 16) + '"';
  const walker = document.createTreeWalker(document.body, NodeFilter.SHOW_TEXT);
  let n;
  while ((n = walker.nextNode())) {
    const p = n.parentElement;
    if (!n.textContent.trim() || !p || p.closest('script,style') || !shown(p)) continue;
    if (!p.closest(roles)) out.unroled.push(n.textContent.trim().slice(0, 24));
  }
  // 자기 글자(안쪽의 다른 역할 요소 글자는 빼고)가 차지한 영역을 그 요소와 바깥 칸들의 테두리 안쪽과 비교한다
  // (절대 위치·기울인 요소에서 멈추고, 넘김·자르기 칸을 만나면 그 안쪽까지만). 세로는 글꼴의 위아래 여유가 있어 글자 크기의 35% 를 넘을 때만
  const px = (v) => parseFloat(v) || 0;
  for (const el of document.querySelectorAll(roles)) {
    const cs = getComputedStyle(el);
    if (!shown(el) || cs.display === 'inline') continue;
    const t = { left: Infinity, top: Infinity, right: -Infinity, bottom: -Infinity, width: 0 };
    const own = document.createTreeWalker(el, NodeFilter.SHOW_TEXT);
    let tn;
    while ((tn = own.nextNode())) {
      if (!tn.textContent.trim() || tn.parentElement.closest(roles) !== el) continue;
      const range = document.createRange(); range.selectNodeContents(tn);
      const rr = range.getBoundingClientRect();
      if (!rr.width) continue;
      t.left = Math.min(t.left, rr.left); t.top = Math.min(t.top, rr.top); t.right = Math.max(t.right, rr.right); t.bottom = Math.max(t.bottom, rr.bottom); t.width = 1;
    }
    if (!t.width) continue;
    const limitY = px(cs.fontSize) * 0.35;
    for (let a = el; a && a !== document.body; a = a.parentElement) {
      const as = a === el ? cs : getComputedStyle(a);
      if (a !== el && (as.overflowX !== 'visible' || as.overflowY !== 'visible')) break;
      const b = a.getBoundingClientRect();
      if (b.width) {
        const dx = Math.max(b.left + px(as.borderLeftWidth) - t.left, t.right - (b.right - px(as.borderRightWidth)), 0);
        const dy = Math.max(b.top + px(as.borderTopWidth) - t.top, t.bottom - (b.bottom - px(as.borderBottomWidth)), 0);
        if (dx > 1 || dy > limitY) {
          out.overflow.push(name(el) + (a === el ? '' : ' → ' + name(a).split(' "')[0] + ' 밖으로') + ' +' + Math.round(dx) + '×' + Math.round(dy) + 'px');
          break;
        }
      }
      if (as.position === 'absolute' || as.position === 'fixed' || as.transform !== 'none') break;
    }
  }
  for (const el of document.querySelectorAll('body *')) {
    if (!shown(el) || !/(auto|scroll)/.test(getComputedStyle(el).overflowY)) continue;
    const dy = el.scrollHeight - el.clientHeight;
    if (dy > 1) out.scrolled.push(name(el).split(' "')[0] + ' ' + dy + 'px');
  }
  return JSON.stringify(out);
})()
'@

function Save-HtmlShot([string]$path, [string]$shot, [string]$state, [string]$png) {
  $edge = Find-Edge
  $profileDir = Join-Path $Out 'edge-profile'   # 매번 같은 임시 프로필 (구글 글꼴 캐시를 다시 쓴다)
  $null = New-Item -ItemType Directory -Force -Path $profileDir
  $portFile = Join-Path $profileDir 'DevToolsActivePort'
  if (Test-Path -LiteralPath $portFile) { Remove-Item -LiteralPath $portFile -Force }

  # --allow-file-access-from-files: file 주소의 시안이 저장소의 제목 글꼴(상대 경로)을 읽게 한다. 이 임시 프로필에서만 쓴다
  $edgeArgs = @('--headless=new', '--disable-gpu', '--hide-scrollbars', '--mute-audio', '--no-first-run', '--no-default-browser-check',
    '--disable-extensions', '--allow-file-access-from-files', '--force-device-scale-factor=1', '--window-size=1920,1080',
    '--remote-debugging-port=0', ('"--user-data-dir={0}"' -f $profileDir), 'about:blank')
  $proc = Start-Process -FilePath $edge -ArgumentList $edgeArgs -PassThru -WindowStyle Hidden
  $ws = $null
  try {
    $deadline = (Get-Date).AddSeconds(20)
    while (-not (Test-Path -LiteralPath $portFile)) {
      if ((Get-Date) -gt $deadline) { throw 'Edge 헤드리스가 DevTools 포트를 열지 않았다.' }
      Start-Sleep -Milliseconds 150
    }
    Start-Sleep -Milliseconds 150
    $port = (Get-Content -LiteralPath $portFile -TotalCount 1).Trim()
    # Windows PowerShell 은 JSON 배열을 한 덩어리로 넘기므로 ForEach-Object 로 풀어서 고른다
    $target = Invoke-RestMethod -Uri "http://127.0.0.1:$port/json/list" -UseBasicParsing | ForEach-Object { $_ } | Where-Object { $_.type -eq 'page' } | Select-Object -First 1
    if (-not $target) { throw 'Edge 에 열린 페이지가 없다.' }

    $ws = New-Object System.Net.WebSockets.ClientWebSocket
    $ws.ConnectAsync([Uri]$target.webSocketDebuggerUrl, [Threading.CancellationToken]::None).GetAwaiter().GetResult()

    $null = Invoke-Cdp $ws 'Emulation.setDeviceMetricsOverride' @{ width = 1920; height = 1080; deviceScaleFactor = 1; mobile = $false }
    $null = Invoke-Cdp $ws 'Runtime.enable'
    $null = Invoke-Cdp $ws 'Page.enable'
    $query = '?shot=' + [Uri]::EscapeDataString($shot) + $(if ($state) { '&state=' + [Uri]::EscapeDataString($state) } else { '' })
    $url = ([Uri]$path).AbsoluteUri + $query
    $null = Invoke-Cdp $ws 'Page.navigate' @{ url = $url }

    $deadline = (Get-Date).AddSeconds($TimeoutSec)
    while ($true) {
      $flag = Invoke-Js $ws "(document.documentElement.dataset.shotError ? 'error' : document.documentElement.dataset.ready || '')"
      if ($flag -eq '1' -or $flag -eq 'error') { break }
      if ((Get-Date) -gt $deadline) { throw "시안이 $TimeoutSec 초 안에 data-ready 를 붙이지 않았다 (글꼴을 못 받았거나 찍기 모드가 없는 파일)." }
      Start-Sleep -Milliseconds 200
    }
    $info = (Invoke-Js $ws $infoJs) | ConvertFrom-Json
    if ($info.error) { throw "시안 찍기 모드 오류: $($info.error) — 화면·상태 id 는 시안 파일 맨 위 주석에 있다." }

    $shotRes = Invoke-Cdp $ws 'Page.captureScreenshot' @{ format = 'png'; fromSurface = $true }
    $m = [regex]::Match($shotRes, '"data":"([^"]+)"')
    if (-not $m.Success) { throw '스크린샷을 받지 못했다.' }
    [IO.File]::WriteAllBytes($png, [Convert]::FromBase64String($m.Groups[1].Value))
    return $info
  } finally {
    if ($ws) { try { $null = Invoke-Cdp $ws 'Browser.close' } catch { } ; $ws.Dispose() }
    if (-not $proc.WaitForExit(5000)) { Stop-Process -Id $proc.Id -Force -ErrorAction SilentlyContinue }
  }
}

# ---------- 1. 시안 찍기 ----------
$htmlPng = Join-Path $Out "${base}_html.png"
$info = Save-HtmlShot $htmlPath $Shot $State $htmlPng
$titleNote = if ($info.title -eq 'TmonMonsori') { 'TmonMonsori (로컬 티몬 몬소리체)' } else { "$($info.title) — 로컬 티몬 몬소리체가 쓰이지 않았다. 게임과 제목 글자가 다르게 나온다" }
Write-Output ("시안: {0}  ({1}×{2})" -f $htmlPng, $info.w, $info.h)
Write-Output ("  제목 글꼴: {0}" -f $titleNote)
Write-Output ("  역할 클래스 없는 글자: {0}{1}" -f $info.unroled.Count, $(if ($info.unroled.Count) { ' — ' + (($info.unroled | Select-Object -First 8) -join ' · ') } else { '' }))
Write-Output ("  칸을 넘친 글자: {0}{1}" -f $info.overflow.Count, $(if ($info.overflow.Count) { ' — ' + (($info.overflow | Select-Object -First 8) -join ' · ') } else { '' }))
Write-Output ("  넘겨 읽는 칸: {0}" -f $(if ($info.scrolled.Count) { $info.scrolled -join ' · ' } else { '없음' }))
Write-Output ("  페이지 오류: {0}{1}" -f $script:pageErrors.Count, $(if ($script:pageErrors.Count) { ' — ' + ($script:pageErrors -join ' | ') } else { '' }))
if ($HtmlOnly) { return }

# ---------- 2. 게임 캡처를 1920×1080 으로 ----------
$a = [UiCompare.Img]::Load($htmlPng)
$raw = [UiCompare.Img]::Load($unityPath)
if ([math]::Abs($raw.Width * 9 - $raw.Height * 16) -gt [math]::Max(16, $raw.Height * 16 * 0.002)) {
  throw ("게임 캡처가 16:9 가 아니다 ({0}×{1}). Game 창을 1920×1080 (또는 16:9) 으로 두고 다시 찍는다." -f $raw.Width, $raw.Height)
}
$b = if ($raw.Width -eq 1920 -and $raw.Height -eq 1080) { $raw } else { [UiCompare.Img]::Fit($raw, 1920, 1080) }
if ($b -ne $raw) { Write-Output ("게임: {0}×{1} → 1920×1080 으로 맞춤" -f $raw.Width, $raw.Height) }

# ---------- 3. 그림 셋 ----------
$sidePath = Join-Path $Out "${base}_side.png"
$overPath = Join-Path $Out "${base}_overlay.png"
$diffPath = Join-Path $Out "${base}_diff.png"
$label = "$($Shot.ToUpperInvariant())$(if ($State) { ' · ' + $State } else { '' })"
$side = [UiCompare.Img]::Side($a, $b, "◀ 시안  $label", "게임  $([IO.Path]::GetFileName($unityPath)) ▶")
$side.Save($sidePath, [Drawing.Imaging.ImageFormat]::Png)
$over = [UiCompare.Img]::Overlay($a, $b)
$over.Save($overPath, [Drawing.Imaging.ImageFormat]::Png)
$ratio = 0.0
$diff = [UiCompare.Img]::Diff($a, $b, 32, [ref]$ratio)
$diff.Save($diffPath, [Drawing.Imaging.ImageFormat]::Png)
foreach ($img in @($a, $raw, $b, $side, $over, $diff)) { if ($img) { $img.Dispose() } }

Write-Output ("나란히: {0}" -f $sidePath)
Write-Output ("겹침:   {0}" -f $overPath)
Write-Output ("차이:   {0}  (다른 픽셀 {1:P1})" -f $diffPath, $ratio)
Write-Output '다음: REVIEW_PROMPT.md 를 그대로 서브에이전트에게 주고, 위 그림 셋과 Docs/Design/Screens.md 7.1 표만 함께 준다.'
