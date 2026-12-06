using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Bolzena.Unity.PureTests
{
    /// <summary>
    /// 쓰이지 않는 사도별 연출 신호 분기 — 포트폴리오 14주차 회귀 테스트(11주차 AI 수정 사례, 2026-12-06).
    /// 11주차에 AI 는 9주차 계획대로 FxCueFx 의 미로 · 이드 · 에슈르 분기를 클래스로 옮기려 했다. 확인해 보니 그 신호를 내는
    /// 콘텐츠가 0곳이라 실행되지 않는 코드였다(옮겨도 검증할 수 없음) → 대상을 바꿔 걷어 냈다(ADR-001, 공개 저장소 d1df52f).
    /// 이 시험은 FxCueFx 의 case 분기가 받는 신호 이름이 모두 콘텐츠의 {"k":"cue","id":…} 에 있는지 본다 — 내는 곳 없는 분기가 다시 생기면 실패.
    /// 범위: FxCueFx 안의 case 분기만. CUE2 표(Cue.cs) 는 이 시험이 보지 않는다.
    /// </summary>
    public class CueBranchTests
    {
        /// <summary>실행 파일 폴더 · 지금 폴더에서 위로 올라가며 rel 이 있는 첫 폴더. 없으면 null.</summary>
        static string FindUp(string rel)
        {
            foreach (var start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
                for (var d = new DirectoryInfo(start); d != null; d = d.Parent)
                {
                    string p = Path.Combine(d.FullName, rel);
                    if (Directory.Exists(p)) return p;
                }
            return null;
        }

        /// <summary>BattleDirector*.cs 에서 FxCueFx 본문을 찾아 그 안의 case "…" 이름. 함수를 못 찾으면 null.</summary>
        static List<string> CueCases(string scripts)
        {
            foreach (var f in Directory.GetFiles(scripts, "BattleDirector*.cs"))
            {
                string src = File.ReadAllText(f);
                int at = src.IndexOf("IEnumerator FxCueFx(", StringComparison.Ordinal);
                if (at < 0) continue;
                int open = src.IndexOf('{', at), depth = 0, end = open;
                for (; end < src.Length; end++)
                {
                    if (src[end] == '{') depth++;
                    else if (src[end] == '}' && --depth == 0) break;
                }
                string body = src.Substring(open, end - open + 1);
                return Regex.Matches(body, "case\\s+\"([^\"]+)\"\\s*:").Select(m => m.Groups[1].Value).ToList();
            }
            return null;
        }

        /// <summary>게임이 읽는 콘텐츠(밑줄로 시작하는 작업 폴더 _gen · _measure · _ref 제외)의 {"k":"cue"} id 전부.</summary>
        static HashSet<string> ContentCues(string content)
        {
            var ids = new HashSet<string>();
            void Walk(JsonElement e)
            {
                if (e.ValueKind == JsonValueKind.Object)
                {
                    if (e.TryGetProperty("k", out var k) && k.ValueKind == JsonValueKind.String && k.GetString() == "cue"
                        && e.TryGetProperty("id", out var id) && id.ValueKind == JsonValueKind.String) ids.Add(id.GetString());
                    foreach (var p in e.EnumerateObject()) Walk(p.Value);
                }
                else if (e.ValueKind == JsonValueKind.Array) foreach (var x in e.EnumerateArray()) Walk(x);
            }
            var opt = new JsonDocumentOptions { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };
            foreach (var top in Directory.GetDirectories(content).Where(d => !Path.GetFileName(d).StartsWith("_")))
                foreach (var f in Directory.GetFiles(top, "*.json", SearchOption.AllDirectories))
                {
                    if (Path.GetRelativePath(content, f).Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(s => s.StartsWith("_"))) continue;
                    using var doc = JsonDocument.Parse(File.ReadAllText(f), opt);
                    Walk(doc.RootElement);
                }
            return ids;
        }

        [Test] public void 연출_신호_분기는_콘텐츠가_내는_신호만_받는다()
        {
            string scripts = FindUp(Path.Combine("Assets", "Bolzena", "Scripts"));
            string content = Environment.GetEnvironmentVariable("BZ_CONTENT") is string bc && bc.Length > 0 ? bc : FindUp("bolzena-content-v2");
            if (scripts == null || content == null || !Directory.Exists(content)) Assert.Ignore("bolzena-unity 스크립트나 bolzena-content-v2 를 못 찾았다(BZ_CONTENT 로 줄 수 있다)");

            var cases = CueCases(scripts);
            Assert.That(cases, Is.Not.Null, "BattleDirector*.cs 에서 FxCueFx 를 못 찾았다 — 이름이 바뀌었으면 이 시험도 고친다");
            var emitted = ContentCues(content);
            Assert.That(emitted, Is.Not.Empty, "콘텐츠에서 cue 를 하나도 못 읽었다 — 읽는 법이 틀렸는지");

            var dead = cases.Where(c => !emitted.Contains(c)).Distinct().ToList();
            Assert.That(dead, Is.Empty, $"FxCueFx 에 콘텐츠가 내지 않는 신호 분기 {dead.Count}개(콘텐츠가 내는 cue: {string.Join(", ", emitted.OrderBy(x => x))}): {string.Join(", ", dead)}");
        }
    }
}
