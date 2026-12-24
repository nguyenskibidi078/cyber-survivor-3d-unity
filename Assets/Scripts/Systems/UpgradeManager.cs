using System;
using System.Collections.Generic;
using UnityEngine;

namespace CyberSurvivor
{
    public enum UpgradeId
    {
        MultiShot,
        FireRate,
        PlasmaDamage,
        OrbitalBlade,
        ChainLightning,
        MaxHpRepair,
        MoveSpeedMagnet
    }

    public sealed class UpgradeOption
    {
        public UpgradeId Id;
        public string Title;
        public string Description;
        public int CurrentLevel;
        public int MaxLevel;
        public Color AccentColor;
    }

    /// <summary>
    /// Stackable roguelike upgrade catalog offering 3 random non-maxed cards on every level-up.
    /// </summary>
    public sealed class UpgradeManager : MonoBehaviour
    {
        public static UpgradeManager Instance { get; private set; }

        private readonly Dictionary<UpgradeId, int> _levels = new Dictionary<UpgradeId, int>();
        private readonly List<UpgradeOption> _currentChoices = new List<UpgradeOption>();

        public IReadOnlyList<UpgradeOption> CurrentChoices => _currentChoices;

        private sealed class UpgradeDef
        {
            public UpgradeId Id;
            public string Title;
            public string Description;
            public int MaxLevel;
            public Color Color;
        }

        private static readonly UpgradeDef[] Catalog =
        {
            new UpgradeDef
            {
                Id = UpgradeId.MultiShot,
                Title = "ĐA NÒNG PLASMA",
                Description = "+1 tia đạn bắn quạt mỗi phát",
                MaxLevel = 4,
                Color = new Color(0.15f, 0.92f, 1f)
            },
            new UpgradeDef
            {
                Id = UpgradeId.FireRate,
                Title = "QUÁ TẢI XUNG NHỊP",
                Description = "+24% tốc độ bắn vũ khí chính",
                MaxLevel = 5,
                Color = new Color(1f, 0.78f, 0.2f)
            },
            new UpgradeDef
            {
                Id = UpgradeId.PlasmaDamage,
                Title = "LÕI XUYÊN GIÁP",
                Description = "+30% sát thương & +1 độ xuyên",
                MaxLevel = 5,
                Color = new Color(1f, 0.35f, 0.42f)
            },
            new UpgradeDef
            {
                Id = UpgradeId.OrbitalBlade,
                Title = "KIẾM QUỸ ĐẠO",
                Description = "+1 lưỡi kiếm năng lượng xoay quanh",
                MaxLevel = 6,
                Color = new Color(0.2f, 1f, 0.75f)
            },
            new UpgradeDef
            {
                Id = UpgradeId.ChainLightning,
                Title = "SÉT CAO THẾ",
                Description = "Mở khóa / nâng cấp sét giật chuỗi",
                MaxLevel = 5,
                Color = new Color(0.65f, 0.6f, 1f)
            },
            new UpgradeDef
            {
                Id = UpgradeId.MaxHpRepair,
                Title = "GIÁP NANO",
                Description = "+35 Máu tối đa & hồi 50% máu",
                MaxLevel = 5,
                Color = new Color(0.35f, 1f, 0.45f)
            },
            new UpgradeDef
            {
                Id = UpgradeId.MoveSpeedMagnet,
                Title = "ĐỘNG CƠ & NAM CHÂM",
                Description = "+14% tốc chạy & +2.6m hút XP",
                MaxLevel = 4,
                Color = new Color(0.95f, 0.4f, 1f)
            }
        };

        private void Awake()
        {
            Instance = this;
            ResetUpgrades();
        }

        public void ResetUpgrades()
        {
            _levels.Clear();
            _currentChoices.Clear();
            foreach (UpgradeDef def in Catalog)
            {
                _levels[def.Id] = 0;
            }
        }

        public IReadOnlyList<UpgradeOption> RollChoices()
        {
            _currentChoices.Clear();
            List<UpgradeDef> pool = new List<UpgradeDef>();

            for (int i = 0; i < Catalog.Length; i++)
            {
                UpgradeDef def = Catalog[i];
                if (GetLevel(def.Id) < def.MaxLevel)
                {
                    pool.Add(def);
                }
            }

            if (pool.Count == 0)
            {
                // Fallback heal option if player maxed everything
                _currentChoices.Add(new UpgradeOption
                {
                    Id = UpgradeId.MaxHpRepair,
                    Title = "HỒI PHỤC TOÀN DIỆN",
                    Description = "Hồi 60% máu tối đa ngay lập tức",
                    CurrentLevel = 0,
                    MaxLevel = 1,
                    AccentColor = new Color(0.35f, 1f, 0.45f)
                });
                return _currentChoices;
            }

            for (int pick = 0; pick < 3 && pool.Count > 0; pick++)
            {
                int idx = UnityEngine.Random.Range(0, pool.Count);
                UpgradeDef def = pool[idx];
                pool.RemoveAt(idx);

                _currentChoices.Add(new UpgradeOption
                {
                    Id = def.Id,
                    Title = def.Title,
                    Description = def.Description,
                    CurrentLevel = GetLevel(def.Id),
                    MaxLevel = def.MaxLevel,
                    AccentColor = def.Color
                });
            }

            return _currentChoices;
        }

        public void ApplyChoice(int index)
        {
            if (index < 0 || index >= _currentChoices.Count)
            {
                return;
            }

            UpgradeId id = _currentChoices[index].Id;
            _levels[id] = GetLevel(id) + 1;

            switch (id)
            {
                case UpgradeId.MultiShot:
                    if (WeaponSystem.Instance != null) WeaponSystem.Instance.ProjectileCount += 1;
                    break;

                case UpgradeId.FireRate:
                    if (WeaponSystem.Instance != null) WeaponSystem.Instance.FireRate *= 1.24f;
                    break;

                case UpgradeId.PlasmaDamage:
                    if (WeaponSystem.Instance != null)
                    {
                        WeaponSystem.Instance.BaseDamage *= 1.30f;
                        WeaponSystem.Instance.PierceCount += 1;
                    }
                    break;

                case UpgradeId.OrbitalBlade:
                    if (OrbitalBladeSystem.Instance != null) OrbitalBladeSystem.Instance.AddBlade();
                    break;

                case UpgradeId.ChainLightning:
                    if (ChainLightningSystem.Instance != null) ChainLightningSystem.Instance.UpgradeLevel();
                    break;

                case UpgradeId.MaxHpRepair:
                    if (PlayerController.Instance != null) PlayerController.Instance.AddMaxHpAndHeal(35f, 0.50f);
                    break;

                case UpgradeId.MoveSpeedMagnet:
                    if (PlayerController.Instance != null) PlayerController.Instance.AddMoveSpeedAndMagnet(0.14f, 2.6f);
                    break;
            }
        }

        public int GetLevel(UpgradeId id)
        {
            return _levels.TryGetValue(id, out int lv) ? lv : 0;
        }
    }
}
