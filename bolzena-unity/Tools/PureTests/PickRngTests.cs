using System.Collections.Generic;
using NUnit.Framework;

namespace Bolzena.Unity.PureTests
{
    /// <summary>
    /// 점검 무작위 완전 고정 — 포트폴리오 14주차 회귀 테스트(12주차 AI Reject 사례, 2026-12-06).
    /// 12주차에 AI 는 「씨앗만 걸면(Random.InitState) 궁극기 점검 20명이 모두 비교된다」 고 했으나, 같은 빌드 두 번에서
    /// 에피카 갈래 · 우이(기억) 목소리가 달랐다 — 씨앗을 건 뒤 고르기까지 다른 이펙트가 UnityEngine.Random 을 프레임 수만큼 썼다.
    /// 13주차에 고르기를 PickRng(「무엇을 고르나」 key 마다 FNV-1a 해시 + 씨앗)로 바꿨다(7456f86).
    /// 이 시험은 UltAudit 이 하는 대로 씨앗을 건 뒤, 다른 곳이 난수를 얼마나 쓰든 같은 key 는 같은 값인지 본다.
    /// </summary>
    public class PickRngTests
    {
        [TearDown] public void Off() => PickRng.Clear();

        // UltAudit 의 한 사도 차례: 씨앗을 걸고(UltAudit.cs 와 같은 줄) → 컷인 동안 다른 연출이 난수를 others 번 씀 → 갈래 · 목소리를 고름
        static int PickAfter(int seed, int others, string key, int n)
        {
            PickRng.Seed(seed); UnityEngine.Random.InitState(seed);
            for (int i = 0; i < others; i++) UnityEngine.Random.Range(0, 1000);
            return PickRng.Index(key, n);
        }

        [Test] public void 씨앗을_건_뒤_다른_곳에서_난수를_얼마나_써도_같은_key_는_같은_값()
        {
            // key 는 게임이 쓰는 모양 그대로(BattleDirector.Acts · Cards · Sfx), 씨앗은 점검의 7 + 사도 차례(20명)
            var keys = new[] { ("ult:에피카", 3), ("voice:우이_기억/ultimate", 4), ("card:에피카/1", 2), ("ult:림_혼돈", 5) };
            var differ = new List<string>();
            var seen = new HashSet<int>();   // 늘 같은 값만 내는 「고정」 이 아닌지 — 씨앗이 바뀌면 고르는 값도 바뀌어야 한다
            for (int idx = 0; idx < 20; idx++)
                foreach (var (key, n) in keys)
                {
                    int quiet = PickAfter(7 + idx, 0, key, n);   // 다른 연출이 난수를 안 쓴 실행
                    if (key == "ult:에피카") seen.Add(quiet);
                    foreach (int others in new[] { 1, 7, 60, 333 })   // 프레임 속도 · 이펙트 수에 따라 달라지는 실행
                    {
                        int busy = PickAfter(7 + idx, others, key, n);
                        if (busy != quiet) differ.Add($"씨앗 {7 + idx} · {key} · 다른 곳 {others}번 → {busy} (안 썼을 때 {quiet})");
                    }
                }
            Assert.That(seen.Count, Is.GreaterThan(1), "씨앗 20개에서 에피카 갈래가 한 가지뿐 — 씨앗이 고르기에 안 닿는다");
            Assert.That(differ, Is.Empty, $"씨앗을 걸어도 고르는 값이 실행마다 달라진다 {differ.Count}건:\n" + string.Join("\n", differ.GetRange(0, System.Math.Min(10, differ.Count))));
        }
    }
}
