using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Bolzena.Core.Tests
{
    /// <summary>
    /// 시험 소스가 어느 PC 에서나 돈다 — 포트폴리오 14주차 회귀 테스트(10주차 AI 수정 사례, 2026-12-06).
    /// 10주차에 AI 는 「드라이브 경로 12곳 · Debug.Log 3곳」 이라 했으나 grep 으로 다시 세니 Debug.Log 는 3파일 4곳이었고,
    /// dotnet 에서만 실패한 스키마 시험 4개는 유니티 실행 위치 기준 상대 경로(SchemaTests) 때문이었다 — 목록에 안 잡힌 곳.
    /// 그때 고친 것(TestPaths 로 위로 찾기 · TestPaths.Log)이 되돌아가지 않게, Tests/Editor 의 .cs 를 직접 읽어 셋 다 0곳인지 본다.
    /// 이 파일은 TestPaths 에 기대지 않는다(고치기 전 트리에 넣어도 컴파일되게 — 「고치기 전 실패」 증명용).
    /// </summary>
    public class PortablePathTests
    {
        // 드라이브 절대 경로(예: 드라이브 글자 + 콜론 + 빗금). 글자 앞이 낱말 글자면 안 센다(예: http: 의 p: 같은 것).
        static readonly Regex DRIVE = new Regex(@"(?<![A-Za-z0-9_])[A-Za-z]:[\\/]");
        // 유니티 콘솔 로그 — dotnet 에는 유니티가 없다. 이 파일에 글자가 그대로 있으면 스스로 걸리므로 나눠 쓴다.
        static readonly Regex UNITY_LOG = new Regex("Unity" + "Engine" + @"\s*\.\s*Debug");
        // 실행 위치 기준 상대 경로 문자열(유니티는 프로젝트 폴더, dotnet 은 bin 아래라 서로 다르다)
        static readonly Regex REL = new Regex("\"" + @"\.\.[\\/]");

        /// <summary>지금 폴더 · 실행 파일 폴더에서 위로 올라가며 Tests/Editor(TestKit.cs 가 있는 곳)를 찾는다. 없으면 null.</summary>
        static string TestsDir()
        {
            foreach (var start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
                for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                {
                    string p = Path.Combine(d.FullName, "Tests", "Editor");
                    if (File.Exists(Path.Combine(p, "TestKit.cs"))) return p;
                }
            return null;
        }

        [Test] public void 시험_소스에_드라이브_절대_경로_유니티_로그_실행_위치_상대_경로가_없다()
        {
            string dir = TestsDir();
            if (dir == null) Assert.Ignore("Tests/Editor 소스 폴더를 못 찾았다(유니티 패키지 캐시 등에서 돌 때)");

            var files = Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories);
            Assert.That(files.Length, Is.GreaterThan(10), "시험 소스를 제대로 찾았는지");

            var bad = new List<string>();
            foreach (var f in files)
            {
                var lines = File.ReadAllLines(f);
                for (int i = 0; i < lines.Length; i++)
                {
                    string why = DRIVE.IsMatch(lines[i]) ? "드라이브 절대 경로"
                        : UNITY_LOG.IsMatch(lines[i]) ? "유니티 로그"
                        : REL.IsMatch(lines[i]) ? "실행 위치 상대 경로"
                        : null;
                    if (why != null) bad.Add($"{why} — {Path.GetFileName(f)}:{i + 1}: {lines[i].Trim()}");
                }
            }
            Assert.That(bad, Is.Empty, $"PC 마다 다른 경로 · 유니티 의존 {bad.Count}곳(위로 찾기는 TestPaths.FindUp · 로그는 TestPaths.Log):\n" + string.Join("\n", bad.Take(30)));
        }
    }
}
