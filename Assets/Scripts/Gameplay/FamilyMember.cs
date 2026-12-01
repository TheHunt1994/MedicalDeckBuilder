using System.Collections.Generic;
using MedicalDeck.Data;
using UnityEngine;

namespace MedicalDeck.Gameplay
{
    public enum FamilySide
    {
        Player,
        Enemy
    }

    public class ActiveBuff
    {
        public string buffId;
        public int amount;
        public int remainingRounds;
    }

    public class FamilyMember
    {
        public FamilyMemberData Data { get; }
        public FamilySide Side { get; }
        public int CurrentHealth { get; private set; }
        public int Infection { get; private set; }
        public bool IsDead => CurrentHealth <= 0;

        public HealthStage Stage
        {
            get
            {
                if (IsDead) return HealthStage.Dead;
                if (CurrentHealth * 100 < Data.maxHealth * Data.injuredBelowPercent) return HealthStage.Injured;
                return HealthStage.Full;
            }
        }

        public Sprite StageArt => Data.GetStageArt(Stage);

        private readonly List<ActiveBuff> buffs = new List<ActiveBuff>();
        public IReadOnlyList<ActiveBuff> Buffs => buffs;

        public event System.Action<FamilyMember> OnStatsChanged;
        public event System.Action<FamilyMember> OnDeath;
        public event System.Action<string, Color> OnEffectText;

        public FamilyMember(FamilyMemberData data, FamilySide side)
        {
            Data = data;
            Side = side;
            CurrentHealth = data.maxHealth;
            Infection = 0;
        }

        public void ApplyDamage(int amount)
        {
            if (amount <= 0 || IsDead) return;
            int before = CurrentHealth;
            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            CheckDeath();
            if (before > CurrentHealth) FireEffectText($"-{before - CurrentHealth}", new Color(1f, 0.35f, 0.35f));
            OnStatsChanged?.Invoke(this);
        }

        public void ApplyInfection(int amount)
        {
            if (amount <= 0 || IsDead) return;
            Infection += amount;
            FireEffectText($"?+{amount}", new Color(0.45f, 0.95f, 0.45f));
            OnStatsChanged?.Invoke(this);
        }

        public void ApplyHeal(int amount)
        {
            if (amount <= 0 || IsDead) return;
            int before = CurrentHealth;
            CurrentHealth = Mathf.Min(CurrentHealth + amount, Data.maxHealth);
            if (CurrentHealth > before) FireEffectText($"+{CurrentHealth - before}", new Color(0.35f, 1f, 0.45f));
            OnStatsChanged?.Invoke(this);
        }

        public void RestoreFullHealth()
        {
            if (IsDead) return;
            int before = CurrentHealth;
            CurrentHealth = Data.maxHealth + GetBuffAmount("max_health");
            if (CurrentHealth > before) FireEffectText($"+{CurrentHealth - before}", new Color(0.35f, 1f, 0.45f));
            OnStatsChanged?.Invoke(this);
        }

        public void CleanseInfection(int amount)
        {
            if (amount <= 0 || IsDead) return;
            int before = Infection;
            Infection = Mathf.Max(0, Infection - amount);
            if (before > Infection) FireEffectText($"-?{before - Infection}", new Color(0.4f, 0.8f, 1f));
            OnStatsChanged?.Invoke(this);
        }

        public void AddOneShotDiseaseAmplify(int percent)
        {
            if (IsDead || Infection <= 0 || percent <= 0) return;
            Infection += Mathf.RoundToInt(Infection * percent / 100f);
            FireEffectText($"?{Infection}", new Color(0.45f, 0.95f, 0.45f));
            OnStatsChanged?.Invoke(this);
        }

        public void AddOneShotDiseaseAmplify() => AddOneShotDiseaseAmplify(100);

        public void AddBuff(string buffId, int amount, int duration)
        {
            if (IsDead) return;
            var existing = buffs.Find(b => b.buffId == buffId);
            if (existing != null)
            {
                existing.amount = Mathf.Max(existing.amount, amount);
                existing.remainingRounds = Mathf.Max(existing.remainingRounds, duration);
            }
            else
            {
                buffs.Add(new ActiveBuff { buffId = buffId, amount = amount, remainingRounds = duration });
            }
            FireEffectText($"[{buffId} +{amount}]", new Color(1f, 0.9f, 0.3f));
            OnStatsChanged?.Invoke(this);
        }

        public int GetBuffAmount(string buffId)
        {
            var buff = buffs.Find(b => b.buffId == buffId);
            return buff != null ? buff.amount : 0;
        }

        public void TickBuffs()
        {
            if (IsDead) return;
            for (int i = buffs.Count - 1; i >= 0; i--)
            {
                buffs[i].remainingRounds--;
                if (buffs[i].remainingRounds <= 0) buffs.RemoveAt(i);
            }
            OnStatsChanged?.Invoke(this);
        }

        public void TickInfection(int damagePerStack)
        {
            if (IsDead || Infection <= 0) return;
            ApplyDamage(Infection * damagePerStack);
        }

        private void FireEffectText(string text, Color color)
        {
            OnEffectText?.Invoke(text, color);
        }

        private void CheckDeath()
        {
            if (!IsDead) return;
            buffs.Clear();
            Infection = 0;
            OnDeath?.Invoke(this);
        }
    }
}