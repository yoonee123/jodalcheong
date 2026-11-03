using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Jodal.PressLab.EditorTools
{
    // 제출용 Windows exe (T-004, PRD 4.1). 방 구조 씬 하나를 64비트 exe 로 뽑고 실행 안내문과 함께 ZIP 하나로 묶는다.
    // 출력 (Game/Builds 는 git 이 무시한다): Builds/win/JodalGeomsu/JodalGeomsu.exe, Builds/win/JodalGeomsu_Windows.zip
    // ZIP 안: 맨 위에 실행 안내문, 그 옆에 게임 폴더 JodalGeomsu 하나.
    // Player 설정(회사·제품 이름 · 전체 화면 창)은 ProjectSettings 에 저장된 값을 그대로 쓴다. 개발 빌드가 아니라 Dev/AutoPilot 은 빠진다.
    // 배치모드: -executeMethod Jodal.PressLab.EditorTools.WindowsBuild.Build
    public static class WindowsBuild
    {
        public const string Scene = "Assets/Scenes/LabRoomProto.unity";
        public const string ExeName = "JodalGeomsu";
        const string OutDir = "Builds/win";     // 프로젝트 폴더(Game) 기준
        const string ZipName = ExeName + "_Windows.zip";
        const string ReadmeName = "실행 안내.txt";

        static readonly string[] Readme =
        {
            "조달 검수 (가제) — 실행 안내",
            "",
            "[실행]",
            "1. 이 ZIP 파일의 압축을 먼저 풉니다. ZIP 을 연 채로 실행하면 켜지지 않을 수 있습니다.",
            "2. 풀린 " + ExeName + " 폴더를 열고 " + ExeName + ".exe 를 더블클릭합니다.",
            "   같은 폴더의 다른 파일·폴더도 함께 있어야 실행됩니다. exe 만 따로 옮기지 마세요.",
            "3. 설치 없이 바로 화면 전체로 켜집니다.",
            "",
            "[처음 실행할 때 Windows 보안 경고가 뜨면]",
            "\"Windows의 PC 보호\" 파란 창이 뜰 수 있습니다.",
            "창 안의 \"추가 정보\" 를 누른 뒤, 아래에 생기는 \"실행\" 버튼을 누르세요.",
            "",
            "[조작]",
            "- 모든 조작은 마우스 하나로 됩니다 (누르기 · 끌기 · 문지르기).",
            "- 키보드는 보조입니다: 걷기 A·D (←·→), 물건 열기 E, 닫기·일시정지 Esc, 낙하 시험 Space, 내열 시험 ↑·↓.",
            "- 화면 오른쪽 위 일시정지 버튼(또는 Esc): 계속하기 · 처음부터 · 소리 · 조작 안내 · 끝내기.",
            "",
            "[끄기]",
            "타이틀·일시정지의 끝내기 버튼(또는 Alt + F4)으로 게임을 끕니다.",
            "",
            "[필요 사양]",
            "Windows 10 · 11 (64비트)",
        };

        [MenuItem("Tools/조달 검수/빌드: Windows exe")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[빌드] Play Mode 를 끄고 다시 하세요.");
                return;
            }
            var root = Path.GetFullPath(OutDir);
            var folder = Path.Combine(root, ExeName);
            var zip = Path.Combine(root, ZipName);
            try
            {
                // 지난 빌드의 남은 파일이 ZIP 에 섞이지 않게 게임 폴더를 비운다 (실행 중인 exe 가 있으면 여기서 멈춘다)
                if (Directory.Exists(folder)) Directory.Delete(folder, true);
                if (File.Exists(zip)) File.Delete(zip);
            }
            catch (Exception e) when (e is IOException || e is UnauthorizedAccessException)
            {
                Debug.LogError($"[빌드] 지난 빌드를 지우지 못했습니다 — 켜 둔 게임을 끄고 다시 하세요: {e.Message}");
                return;
            }
            Directory.CreateDirectory(root);

            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { Scene },
                locationPathName = Path.Combine(folder, ExeName + ".exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            });
            var s = report.summary;
            if (s.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[빌드] 실패: {s.result} · 오류 {s.totalErrors}");
                return;
            }

            var readme = Path.Combine(root, ReadmeName);
            File.WriteAllText(readme, string.Join("\r\n", Readme) + "\r\n", new UTF8Encoding(true));    // 메모장이 바로 읽게 BOM 을 붙인다
            using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            {
                archive.CreateEntryFromFile(readme, ReadmeName, System.IO.Compression.CompressionLevel.Optimal);
                foreach (var file in Directory.GetFiles(folder, "*", SearchOption.AllDirectories))
                {
                    var rel = file.Substring(folder.Length + 1).Replace('\\', '/');
                    if (rel.Contains("DoNotShip") || rel.Contains("DontShip")) continue;   // Burst · IL2CPP 디버그 폴더는 내보내지 않는다
                    archive.CreateEntryFromFile(file, ExeName + "/" + rel, System.IO.Compression.CompressionLevel.Optimal);
                }
            }
            var mb = new FileInfo(zip).Length / (1024f * 1024f);
            Debug.Log($"[빌드] Windows exe 완료 — {s.totalTime.TotalSeconds:0}초, 빌드 {s.totalSize / (1024f * 1024f):0.0} MB, ZIP {mb:0.0} MB\n{zip}");
        }
    }
}
