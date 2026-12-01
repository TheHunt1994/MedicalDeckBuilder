using System.Collections.Generic;
using MedicalDeck.Data;
using UnityEngine;

namespace MedicalDeck.Gameplay
{
    public class EnemyAI : MonoBehaviour
    {
        [SerializeField] private float turnDelaySeconds = 1f;
        [SerializeField] private RectTransform enemyCursor;
        [SerializeField] private float cursorSpeed = 650f;

        public void TakeTurn(MatchManager match)
        {
            StartCoroutine(RunTurn(match));
        }

        private System.Collections.IEnumerator RunTurn(MatchManager match)
        {
            yield return new WaitForSeconds(turnDelaySeconds);
            if (enemyCursor != null) enemyCursor.gameObject.SetActive(true);

            int plays = Random.Range(1, 3);
            for (int i = 0; i < plays; i++)
            {
                if (match.Phase != MatchPhase.EnemyTurn) yield break;
                var hand = match.EnemyDeck.Hand;
                if (hand.Count == 0) break;

                CardData chosen = null;
                FamilyMember target = null;
                PickCardAndTarget(match, hand, ref chosen, ref target);
                if (chosen == null) break;

                var handView = match.EnemyHandView;
                var view = handView != null ? handView.GetViewFor(chosen) : null;

                if (enemyCursor != null && view != null)
                {
                    yield return MoveCursorTo(view.transform.position);
                    yield return new WaitForSeconds(Random.Range(0.15f, 0.35f));
                }

                if (view != null) view.SetFaceDown(false, null);
                yield return new WaitForSeconds(Random.Range(0.7f, 1.1f));

                if (target != null)
                {
                    match.SetTargetHighlight(target, true);
                    if (enemyCursor != null) yield return MoveCursorTo(match.GetMemberViewPosition(target));
                    yield return new WaitForSeconds(Random.Range(0.3f, 0.6f));
                }

                match.PlayEnemyCard(chosen, target);
                match.SetTargetHighlight(target, false);
                yield return new WaitForSeconds(turnDelaySeconds);
            }

            if (enemyCursor != null) enemyCursor.gameObject.SetActive(false);

            if (match.Phase == MatchPhase.EnemyTurn)
            {
                match.EndTurn(FamilySide.Enemy);
            }
        }

        private System.Collections.IEnumerator MoveCursorTo(Vector3 screenPos)
        {
            Vector2 from = enemyCursor.anchoredPosition;
            Vector2 to = screenPos;
            float dist = Vector2.Distance(from, to);
            float duration = Mathf.Max(0.2f, dist / cursorSpeed);
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                enemyCursor.anchoredPosition = Vector2.Lerp(from, to, Mathf.Clamp01(elapsed / duration));
                yield return null;
            }
            enemyCursor.anchoredPosition = to;
        }

        private void PickCardAndTarget(MatchManager match, IReadOnlyList<CardData> hand, ref CardData chosen, ref FamilyMember target)
        {
            var playerTargets = match.GetAliveMembers(FamilySide.Player);
            var enemyTargets = match.GetAliveMembers(FamilySide.Enemy);
            bool enemyNeedsHealing = false;
            FamilyMember wounded = null;
            foreach (var m in enemyTargets)
            {
                if (m.CurrentHealth < m.Data.maxHealth / 2) { wounded = m; enemyNeedsHealing = true; break; }
            }

            for (int pass = 0; pass < 2 && chosen == null; pass++)
            {
                for (int i = 0; i < hand.Count; i++)
                {
                    var card = hand[i];
                    bool aggressive = pass == 0;

                    if (card.cardType == CardType.Heal && enemyNeedsHealing && wounded != null)
                    {
                        chosen = card;
                        target = wounded;
                        return;
                    }

                    if (aggressive && card.cardType == CardType.Infection && playerTargets.Count > 0)
                    {
                        chosen = card;
                        target = playerTargets[Random.Range(0, playerTargets.Count)];
                        return;
                    }

                    if (!aggressive && card.validTarget != TargetSide.Ally && playerTargets.Count > 0)
                    {
                        chosen = card;
                        target = playerTargets[Random.Range(0, playerTargets.Count)];
                        return;
                    }

                    if (!aggressive && card.validTarget == TargetSide.Ally && enemyTargets.Count > 0)
                    {
                        chosen = card;
                        target = enemyTargets[Random.Range(0, enemyTargets.Count)];
                        return;
                    }
                }
            }
        }
    }
}