using System;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Jodal.PressLab.EditorTools
{
    // 웹 빌드 (T-004 웹 절반 · T-031 배포 위치 itch.io). 방 구조 씬 하나를 WebGL 로 뽑고 itch.io 에 그대로 올릴 ZIP 하나로 묶는다.
    // 출력 (Game/Builds 는 git 이 무시한다): Builds/web/JodalGeomsu/ (index.html · Build/), Builds/web/JodalGeomsu_Web.zip (index.html 이 ZIP 맨 위)
    // 웹 설정은 빌드할 때마다 ApplyWebSettings 의 값으로 맞춘다 (WebGL 쪽만 — Windows 설정은 건드리지 않는다). 회사 · 제품 이름은 Windows 와 같은 값을 쓴다.
    // 페이지(index.html)는 Unity 틀 대신 WritePage 가 쓴다: 캔버스가 창(itch.io 틀 · 폰 가로 · 전체 화면)을 꽉 채우고,
    // 게임이 비율에 맞춰 방을 옆으로 더 보여 준다 (검은 여백 없음 — 루트 CLAUDE.md Unity 장).
    // 빌드가 끝나면(실패해도) 활성 빌드 대상을 Windows 로 되돌린다 — 다음 작업이 Windows 기준으로 Play · exe 빌드를 하게.
    // 개발 빌드가 아니라 Dev/AutoPilot · TrialBench 는 빠진다.
    // 웹 서버에 올려야 열린다 (index.html 을 더블클릭하면 브라우저가 막는다). 이 PC 에서 볼 때: Builds/web/JodalGeomsu 에서 python -m http.server 8000 --bind 127.0.0.1
    public static class WebBuild
    {
        const string Name = WindowsBuild.ExeName;   // 빌드 파일 이름 (Build/JodalGeomsu.*)
        const string OutDir = "Builds/web";         // 프로젝트 폴더(Game) 기준
        const string ZipName = Name + "_Web.zip";

        [MenuItem("Tools/조달 검수/빌드: Web (itch.io)")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[웹 빌드] Play Mode 를 끄고 다시 하세요.");
                return;
            }
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                Debug.LogError("[웹 빌드] 이 Unity 에 WebGL 빌드 모듈이 없습니다 — Unity Hub 에서 Web Build Support 를 더하세요.");
                return;
            }
            var root = Path.GetFullPath(OutDir);
            var folder = Path.Combine(root, Name);
            var zip = Path.Combine(root, ZipName);
            try
            {
                // 지난 빌드의 남은 파일이 ZIP 에 섞이지 않게 비운다 (로컬 서버가 그 폴더를 잡고 있으면 여기서 멈춘다)
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                if (File.Exists(zip)) File.Delete(zip);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"[웹 빌드] 지난 빌드를 지우지 못했습니다 — 그 폴더를 연 서버 · 창을 끄고 다시 하세요: {e.Message}");
                return;
            }
            Directory.CreateDirectory(root);

            ApplyWebSettings();
            var clock = Stopwatch.StartNew();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);
            var toWeb = clock.Elapsed.TotalSeconds;

            BuildReport report;
            double toWin;
            try
            {
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { WindowsBuild.Scene },
                    locationPathName = folder,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None,
                });
            }
            finally
            {
                var back = Stopwatch.StartNew();
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
                toWin = back.Elapsed.TotalSeconds;
            }

            var s = report.summary;
            if (s.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[웹 빌드] 실패: {s.result} · 오류 {s.totalErrors} (빌드 대상은 Windows 로 되돌림 {toWin:0}초)");
                return;
            }

            WritePage(folder);
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                foreach (var file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                {
                    var rel = file.Substring(folder.Length + 1).Replace('\\', '/');
                    // Build/ 의 .unityweb 는 이미 압축돼 있어 다시 압축하지 않는다
                    var level = rel.EndsWith(".unityweb") ? System.IO.Compression.CompressionLevel.NoCompression : System.IO.Compression.CompressionLevel.Optimal;
                    archive.CreateEntryFromFile(file, rel, level);     // index.html 이 ZIP 맨 위 (itch.io 규칙)
                }
            }
            var mb = new FileInfo(zip).Length / (1024f * 1024f);
            Debug.Log($"[웹 빌드] 완료 — 대상 바꾸기 {toWeb:0}초 · 빌드 {s.totalTime.TotalSeconds:0}초 · Windows 로 되돌리기 {toWin:0}초 · 빌드 {s.totalSize / (1024f * 1024f):0.0} MB · ZIP {mb:0.0} MB\n{zip}");
        }

        // WebGL Player 설정 (웹 쪽만). 값을 바꾸면 통합 보고서의 웹 설정 표도 고친다
        static void ApplyWebSettings()
        {
            // itch.io 는 압축 파일에 Content-Encoding 헤더를 붙인다는 보장이 없다 → Decompression Fallback 으로 헤더가 없으면 로더가 직접 푼다.
            // Gzip: Brotli 보다 조금 크지만 브라우저 안에서 푸는 것과 빌드가 빠르다
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            // 페이지는 WritePage 가 다시 쓴다 — 가장 작은 틀(Default 틀의 TemplateData · 아래 막대가 필요 없다)
            PlayerSettings.WebGL.template = "APPLICATION:Minimal";
            // 코드 최적화: 폰 브라우저에서 돌릴 빌드라 실행 속도 우선 (기본값은 빌드 시간 우선). 이 값은 Library 의 빌드 설정이라 git 에 없다 → 여기서 매번 맞춘다.
            // WebGL 모듈 어셈블리를 직접 참조하면 모듈이 없는 PC 에서 컴파일이 깨지므로 이름으로 찾는다
            var ubs = Type.GetType("UnityEditor.WebGL.UserBuildSettings, UnityEditor.WebGL.Extensions");
            var opt = ubs?.GetProperty("codeOptimization");
            if (opt != null) opt.SetValue(null, Enum.Parse(opt.PropertyType, "RuntimeSpeed"));
            else Debug.LogWarning("[웹 빌드] 코드 최적화 설정을 찾지 못해 지금 값으로 뽑습니다");
        }

        // Unity 틀의 index.html 을 꽉 채우는 페이지로 바꾼다. 불러오는 동안 막대, 실패하면 문구, 경고는 위에 잠깐
        static void WritePage(string folder)
        {
            var build = Path.Combine(folder, "Build");
            string Pick(string part)
            {
                var hit = Directory.GetFiles(build).Select(Path.GetFileName).FirstOrDefault(f => f.StartsWith(Name + part, StringComparison.Ordinal));
                if (hit == null) throw new FileNotFoundException($"[웹 빌드] Build/{Name}{part}* 가 없습니다");
                return hit;
            }
            string Js(string v) => v.Replace("\\", "\\\\").Replace("'", "\\'");

            var page = Page
                .Replace("{TITLE}", WebUtility.HtmlEncode(PlayerSettings.productName))
                .Replace("{LOADER}", Pick(".loader.js"))
                .Replace("{DATA}", Pick(".data"))
                .Replace("{FRAMEWORK}", Pick(".framework.js"))
                .Replace("{CODE}", Pick(".wasm"))
                .Replace("{COMPANY}", Js(PlayerSettings.companyName))
                .Replace("{PRODUCT}", Js(PlayerSettings.productName))
                .Replace("{VERSION}", Js(PlayerSettings.bundleVersion));
            File.WriteAllText(Path.Combine(folder, "index.html"), page, new UTF8Encoding(false));
        }

        const string Page = @"<!DOCTYPE html>
<html lang=""ko"">
<head>
<meta charset=""utf-8"">
<meta name=""viewport"" content=""width=device-width, initial-scale=1, maximum-scale=1, user-scalable=no, viewport-fit=cover"">
<title>{TITLE}</title>
<style>
  html, body { margin: 0; padding: 0; width: 100%; height: 100%; overflow: hidden; background: #11141a; }
  #unity-canvas { position: fixed; left: 0; top: 0; width: 100%; height: 100%; display: block; background: #11141a; outline: none;
    touch-action: none; -webkit-user-select: none; user-select: none; -webkit-touch-callout: none; -webkit-tap-highlight-color: transparent; }
  #loading { position: fixed; left: 50%; top: 50%; transform: translate(-50%, -50%); width: min(60vw, 420px);
    font: 14px/1.5 system-ui, sans-serif; color: #929cab; text-align: center; }
  #bar { height: 10px; border: 2px solid #0a0c10; background: #262c38; }
  #fill { height: 100%; width: 0; background: #f2c94c; }
  #msg { margin-top: 10px; }
  #warn { position: fixed; left: 0; right: 0; top: 0; padding: 6px 10px; display: none;
    font: 13px/1.4 system-ui, sans-serif; color: #1e1a0e; background: #f2c94c; }
</style>
</head>
<body>
<canvas id=""unity-canvas"" tabindex=""-1""></canvas>
<div id=""loading""><div id=""bar""><div id=""fill""></div></div><div id=""msg"">불러오는 중…</div></div>
<div id=""warn""></div>
<script>
(function () {
  var canvas = document.getElementById('unity-canvas');
  var loading = document.getElementById('loading');
  var fill = document.getElementById('fill');
  var msg = document.getElementById('msg');
  var warn = document.getElementById('warn');
  var started = performance.now();
  function banner(text, type) {
    if (type === 'error') { loading.style.display = 'block'; msg.textContent = '실행하지 못했습니다: ' + text; return; }
    warn.textContent = text; warn.style.display = 'block';
    setTimeout(function () { warn.style.display = 'none'; }, 5000);
  }
  var script = document.createElement('script');
  script.src = 'Build/{LOADER}';
  script.onload = function () {
    createUnityInstance(canvas, {
      dataUrl: 'Build/{DATA}',
      frameworkUrl: 'Build/{FRAMEWORK}',
      codeUrl: 'Build/{CODE}',
      streamingAssetsUrl: 'StreamingAssets',
      companyName: '{COMPANY}',
      productName: '{PRODUCT}',
      productVersion: '{VERSION}',
      showBanner: banner
    }, function (p) { fill.style.width = (100 * p) + '%'; }).then(function () {
      loading.style.display = 'none';
      console.log('[웹] 첫 로딩 ' + ((performance.now() - started) / 1000).toFixed(1) + '초');
      canvas.focus();
    }).catch(function (e) { banner(String(e), 'error'); });
  };
  script.onerror = function () { banner('Build/{LOADER} 를 받지 못했습니다', 'error'); };
  document.body.appendChild(script);
})();
</script>
</body>
</html>
";
    }
}
