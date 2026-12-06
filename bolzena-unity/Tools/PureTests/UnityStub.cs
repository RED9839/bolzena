namespace UnityEngine
{
    // PickRng.cs 가 쓰는 UnityEngine.Random 만 대신한다 — 유니티 없이 컴파일 · 시험하려고(2026-12-06, 14주차).
    //   뜻은 유니티와 같게: 온 게임이 함께 쓰는 난수 한 줄기, InitState 로 처음부터 다시. 값(수열)은 유니티와 다르다 — 시험은 값이 아니라 「같은가」 만 본다.
    public static class Random
    {
        static System.Random r = new System.Random();
        public static void InitState(int seed) => r = new System.Random(seed);
        public static int Range(int minInclusive, int maxExclusive) => r.Next(minInclusive, maxExclusive);
        public static float value => (float)r.NextDouble();
    }
}
