using System;
using System.Collections.Generic;

namespace SevenEmbers.Core
{
    public sealed class StageNode
    {
        public int StageNumber { get; }
        public int LaneIndex { get; }
        public StageNodeType NodeType { get; }
        public string Title { get; }
        public string[] EnemyArchetypeIds { get; }

        public StageNode(int stageNumber, int laneIndex, StageNodeType nodeType, string title, string[] enemyArchetypeIds)
        {
            StageNumber = stageNumber;
            LaneIndex = laneIndex;
            NodeType = nodeType;
            Title = title ?? string.Empty;
            EnemyArchetypeIds = enemyArchetypeIds ?? Array.Empty<string>();
        }
    }

    public sealed class StageRow
    {
        public int StageNumber { get; }
        public IReadOnlyList<StageNode> Choices { get; }

        public StageRow(int stageNumber, IReadOnlyList<StageNode> choices)
        {
            StageNumber = stageNumber;
            Choices = choices;
        }
    }

    public sealed class ExpeditionMap
    {
        public SinId SinId { get; }
        public string ChapterTitle { get; }
        public IReadOnlyList<StageRow> Stages { get; }

        public ExpeditionMap(SinId sinId, string chapterTitle, IReadOnlyList<StageRow> stages)
        {
            SinId = sinId;
            ChapterTitle = chapterTitle;
            Stages = stages;
        }

        public StageRow GetStage(int stageNumber)
        {
            if (stageNumber < 1 || stageNumber > Stages.Count)
                throw new ArgumentOutOfRangeException(nameof(stageNumber));
            return Stages[stageNumber - 1];
        }
    }

    /// <summary>
    /// Generates the 20-stage branching expedition map for Chapter 1: Öfke (Wrath).
    /// Stage 10 is strictly the Iron Jailer Mini-Boss; Stage 20 is strictly the 2-Phase Wrath Boss.
    /// </summary>
    public static class ExpeditionMapGenerator
    {
        public const string WrathSwordsman = "wrath_swordsman";
        public const string WrathSpearman = "wrath_spearman";
        public const string WrathReaper = "wrath_reaper";
        public const string WrathAxeman = "wrath_axeman";
        public const string WrathMiniBoss = "wrath_iron_jailer";
        public const string WrathMainBoss = "wrath_chained_oni";

        public static ExpeditionMap GenerateWrathChapterMap(int seed = 1337)
        {
            var rng = new Random(seed);
            var rows = new List<StageRow>(20);
            string[] normalPool = { WrathSwordsman, WrathSpearman, WrathReaper, WrathAxeman };

            for (int stage = 1; stage <= 20; stage++)
            {
                if (stage == 1)
                {
                    rows.Add(new StageRow(1, new[]
                    {
                        new StageNode(1, 0, StageNodeType.Combat, "İlk Kor Kapısı", new[] { WrathSwordsman })
                    }));
                    continue;
                }

                if (stage == 10)
                {
                    rows.Add(new StageRow(10, new[]
                    {
                        new StageNode(10, 0, StageNodeType.MiniBoss, "Ara Boss: Demir Gardiyan", new[] { WrathMiniBoss })
                    }));
                    continue;
                }

                if (stage == 20)
                {
                    rows.Add(new StageRow(20, new[]
                    {
                        new StageNode(20, 0, StageNodeType.MainBoss, "Günah Boss'u: Öfke — Kızıl Oni", new[] { WrathMainBoss })
                    }));
                    continue;
                }

                // Guaranteed early introductions of all 4 Wrath enemy archetypes (Stages 2..4)
                if (stage == 2)
                {
                    rows.Add(new StageRow(2, new[]
                    {
                        new StageNode(2, 0, StageNodeType.Combat, "Mızrak Yolu (Saplama)", new[] { WrathSpearman }),
                        new StageNode(2, 1, StageNodeType.Combat, "Orak Geçidi (Süpürme)", new[] { WrathReaper })
                    }));
                    continue;
                }
                if (stage == 3)
                {
                    rows.Add(new StageRow(3, new[]
                    {
                        new StageNode(3, 0, StageNodeType.Combat, "Kül Balta Meydanı (Ağır Darbe)", new[] { WrathAxeman }),
                        new StageNode(3, 1, StageNodeType.Combat, "Kızıl İkili", new[] { WrathSwordsman, WrathSpearman })
                    }));
                    continue;
                }
                if (stage == 4)
                {
                    rows.Add(new StageRow(4, new[]
                    {
                        new StageNode(4, 0, StageNodeType.Combat, "Orak ve Kılıç", new[] { WrathReaper, WrathSwordsman }),
                        new StageNode(4, 1, StageNodeType.Combat, "Mızrak ve Balta", new[] { WrathSpearman, WrathAxeman })
                    }));
                    continue;
                }

                // Rest Sanctuary choice stages (before Mini-Boss & before Main Boss)
                if (stage == 5 || stage == 9 || stage == 14 || stage == 18)
                {
                    string e1 = normalPool[rng.Next(normalPool.Length)];
                    string e2 = normalPool[(Array.IndexOf(normalPool, e1) + 1 + rng.Next(3)) % normalPool.Length];
                    rows.Add(new StageRow(stage, new[]
                    {
                        new StageNode(stage, 0, StageNodeType.RestSanctuary, "Sönük Ocak (Dinlen / Yadigâr Yükselt)", Array.Empty<string>()),
                        new StageNode(stage, 1, StageNodeType.Combat, "Kızıl Çatışma (Ekstra Yadigâr)", stage >= 11 ? new[] { e1, e2 } : new[] { e1 })
                    }));
                    continue;
                }

                // Elite Trial choice stages
                if (stage == 7 || stage == 16)
                {
                    string elite = stage == 7 ? WrathAxeman : WrathReaper;
                    string support = stage == 7 ? WrathSpearman : WrathAxeman;
                    rows.Add(new StageRow(stage, new[]
                    {
                        new StageNode(stage, 0, StageNodeType.EliteTrial, "Elit Sınav (Nadir Yadigâr)", new[] { elite, support }),
                        new StageNode(stage, 1, StageNodeType.Combat, "Standart Geçit", new[] { WrathSwordsman, normalPool[rng.Next(normalPool.Length)] })
                    }));
                    continue;
                }

                // Standard multi-enemy escalating combat branches (1-2 enemies in 6-8, 2-3 enemies in 11-19)
                int countA = stage >= 15 ? 3 : 2;
                int countB = stage >= 12 ? 2 : 1;
                rows.Add(new StageRow(stage, new[]
                {
                    new StageNode(stage, 0, StageNodeType.Combat, $"Karanlık Yol ({stage}. Aşama)", PickEnemies(rng, normalPool, countA)),
                    new StageNode(stage, 1, StageNodeType.Combat, $"Kor Geçidi ({stage}. Aşama)", PickEnemies(rng, normalPool, countB))
                }));
            }

            return new ExpeditionMap(SinId.Wrath, "Bölüm I: Öfke (Wrath)", rows);
        }

        private static string[] PickEnemies(Random rng, string[] pool, int count)
        {
            var result = new string[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = pool[rng.Next(pool.Length)];
            }
            return result;
        }
    }
}
