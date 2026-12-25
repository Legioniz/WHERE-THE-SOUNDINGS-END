using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using WhereTheSoundingsEnd.Inventory;
using WhereTheSoundingsEnd.Narrative;
using WhereTheSoundingsEnd.World;

namespace WhereTheSoundingsEnd.Economy
{
    /// <summary>
    /// Compact toggleable Fish Bounty & Batch Orders board [B].
    /// Reads live catches in SpatialCargoHold, evaluates matches against
    /// BountyAndBatchOrderPolicy, and pays out through EconomyWalletController.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BountyAndBatchOrderBoard : MonoBehaviour
    {
        private bool isOpen;
        private MaritimeOrderKind activeTab = MaritimeOrderKind.Bounty;
        private Vector2 scrollPos;
        private string lastNotice = string.Empty;

        private readonly Dictionary<string, int> deliveredByOrderId =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private SpatialCargoHold cargoHold;
        private EconomyWalletController wallet;

        private GUIStyle headerStyle;
        private GUIStyle titleStyle;
        private GUIStyle bodyStyle;
        private GUIStyle mutedStyle;
        private Texture2D whitePixel;

        public bool IsOpen => isOpen;
        public MaritimeOrderKind ActiveTab => activeTab;

        private void Awake()
        {
            cargoHold = FindFirstObjectByType<SpatialCargoHold>();
            wallet = FindFirstObjectByType<EconomyWalletController>();
        }

        private void OnDestroy()
        {
            if (whitePixel != null)
            {
                Destroy(whitePixel);
                whitePixel = null;
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.bKey.wasPressedThisFrame)
                isOpen = !isOpen;
        }

        public void Toggle()
        {
            isOpen = !isOpen;
        }

        public int GetDeliveredCount(string orderId)
        {
            int count;
            return !string.IsNullOrEmpty(orderId) && deliveredByOrderId.TryGetValue(orderId, out count)
                ? count
                : 0;
        }

        public bool IsOrderCompleted(string orderId)
        {
            MaritimeOrderDefinition def;
            return BountyAndBatchOrderPolicy.TryGetById(orderId, out def) &&
                   GetDeliveredCount(def.OrderId) >= def.RequiredCount;
        }

        public bool TryDeliverMatchingFromHold(string orderId)
        {
            MaritimeOrderDefinition order;
            if (!BountyAndBatchOrderPolicy.TryGetById(orderId, out order))
            {
                lastNotice = "Order not found.";
                return false;
            }

            if (cargoHold == null)
                cargoHold = FindFirstObjectByType<SpatialCargoHold>();
            if (wallet == null)
                wallet = FindFirstObjectByType<EconomyWalletController>();
            if (cargoHold == null || cargoHold.Placements == null)
            {
                lastNotice = "Cargo hold unavailable.";
                return false;
            }

            int alreadyDelivered = GetDeliveredCount(order.OrderId);
            if (alreadyDelivered >= order.RequiredCount)
            {
                lastNotice = "Order already completed.";
                return false;
            }

            int remaining = order.RequiredCount - alreadyDelivered;
            List<string> matchingInstanceIds = new List<string>();
            IReadOnlyList<CargoPlacement> placements = cargoHold.Placements;

            for (int i = 0; i < placements.Count && matchingInstanceIds.Count < remaining; i++)
            {
                CargoPlacement p = placements[i];
                if (p == null) continue;
                CargoItemDefinition def = cargoHold.GetItemDefinition(p.itemId);
                string matchKey = def != null ? (def.ItemId + " " + def.DisplayName) : p.itemId;
                float weight = p.catchSizeKg > 0f ? p.catchSizeKg : p.saleQuantity;
                bool isAberrant = def != null && def.IsAberrant;

                if (BountyAndBatchOrderPolicy.MatchesCatch(order, matchKey, weight, p.catchLegal, isAberrant))
                    matchingInstanceIds.Add(p.instanceId);
            }

            if (matchingInstanceIds.Count == 0)
            {
                lastNotice = "No matching catch in hold for " + order.Title + ".";
                return false;
            }

            int removedCount = 0;
            for (int i = 0; i < matchingInstanceIds.Count; i++)
            {
                CargoPlacement removed;
                if (cargoHold.TryRemove(matchingInstanceIds[i], out removed))
                    removedCount++;
            }

            if (removedCount == 0)
            {
                lastNotice = "Could not remove matching cargo from hold.";
                return false;
            }

            int nextDelivered = alreadyDelivered + removedCount;
            deliveredByOrderId[order.OrderId] = nextDelivered;

            long beforePayout = BountyAndBatchOrderPolicy.CalculateOrderPayoutCents(order, alreadyDelivered);
            long afterPayout = BountyAndBatchOrderPolicy.CalculateOrderPayoutCents(order, nextDelivered);
            long delta = Math.Max(0L, afterPayout - beforePayout);

            if (wallet != null && delta > 0L)
                wallet.TryApplyTransaction("order." + order.OrderId + "." + nextDelivered, delta);

            lastNotice = nextDelivered >= order.RequiredCount
                ? "Completed " + order.Title + "! Paid $" + (delta / 100m).ToString("0.00") + " (incl. bonus)."
                : "Delivered " + removedCount + " for " + order.Title + " (" + nextDelivered + "/" + order.RequiredCount + ").";
            return true;
        }

        private void EnsureStyles()
        {
            if (whitePixel == null)
            {
                whitePixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                whitePixel.SetPixel(0, 0, Color.white);
                whitePixel.Apply();
            }

            if (headerStyle == null)
            {
                headerStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 14,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = GameColorSystem.UiArtifactAccent }
                };
                titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = GameColorSystem.UiTextPrimary }
                };
                bodyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 11,
                    wordWrap = true,
                    normal = { textColor = GameColorSystem.UiTextPrimary }
                };
                mutedStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 10,
                    wordWrap = true,
                    normal = { textColor = GameColorSystem.UiTextMuted }
                };
            }
        }

        private void OnGUI()
        {
            if (!isOpen || Event.current == null) return;
            EnsureStyles();

            float w = Mathf.Min(470f, Screen.width - 36f);
            float h = Mathf.Min(520f, Screen.height - 64f);
            float x = (Screen.width - w) * 0.5f;
            float y = 78f;

            DrawSolid(new Rect(x, y, w, h), GameColorSystem.UiPanelBackground);
            DrawBorder(new Rect(x, y, w, h), GameColorSystem.UiPanelBorder, 1.5f);

            GUI.Label(new Rect(x + 14f, y + 10f, w - 100f, 22f), "BOUNTIES & BATCH ORDERS  [B]", headerStyle);
            if (GUI.Button(new Rect(x + w - 70f, y + 12f, 56f, 24f), "Close"))
                isOpen = false;

            if (GUI.Button(new Rect(x + 14f, y + 40f, (w - 36f) * 0.5f, 24f),
                activeTab == MaritimeOrderKind.Bounty ? "[ FISH BOUNTIES ]" : "FISH BOUNTIES"))
            {
                activeTab = MaritimeOrderKind.Bounty;
                scrollPos = Vector2.zero;
            }
            if (GUI.Button(new Rect(x + 22f + (w - 36f) * 0.5f, y + 40f, (w - 36f) * 0.5f, 24f),
                activeTab == MaritimeOrderKind.BatchOrder ? "[ BATCH ORDERS ]" : "BATCH ORDERS"))
            {
                activeTab = MaritimeOrderKind.BatchOrder;
                scrollPos = Vector2.zero;
            }

            List<MaritimeOrderDefinition> orders = BountyAndBatchOrderPolicy.GetByKind(activeTab);
            float listTop = y + 74f;
            float listHeight = h - 110f;
            float cardH = 104f;
            Rect viewRect = new Rect(0f, 0f, w - 42f, orders.Count * (cardH + 8f));

            scrollPos = GUI.BeginScrollView(new Rect(x + 12f, listTop, w - 24f, listHeight), scrollPos, viewRect);
            for (int i = 0; i < orders.Count; i++)
            {
                MaritimeOrderDefinition order = orders[i];
                int delivered = GetDeliveredCount(order.OrderId);
                bool done = delivered >= order.RequiredCount;
                float ratio = BountyAndBatchOrderPolicy.CalculateProgressRatio(delivered, order.RequiredCount);
                float cy = i * (cardH + 8f);
                Rect card = new Rect(0f, cy, viewRect.width, cardH);

                DrawSolid(card, new Color(0.06f, 0.10f, 0.12f, 0.92f));
                DrawBorder(card, done ? GameColorSystem.UiPositive : GameColorSystem.UiPanelBorder, 1f);

                GUI.Label(new Rect(10f, cy + 6f, card.width - 108f, 18f), order.Title, titleStyle);
                GUI.Label(new Rect(card.width - 92f, cy + 6f, 82f, 18f),
                    BountyAndBatchOrderPolicy.FormatOrderPayout(order), titleStyle);

                GUI.Label(new Rect(10f, cy + 25f, card.width - 20f, 16f),
                    order.BuyerName + "  ·  " + FieldJournalPolicy.GetRegionDisplayName(order.RegionId) +
                    "  ·  " + delivered + "/" + order.RequiredCount, mutedStyle);

                GUI.Label(new Rect(10f, cy + 43f, card.width - 110f, 34f),
                    BountyAndBatchOrderPolicy.FormatOrderRequirement(order), bodyStyle);

                if (!done && GUI.Button(new Rect(card.width - 96f, cy + 48f, 86f, 24f), "Deliver"))
                    TryDeliverMatchingFromHold(order.OrderId);

                Rect barBg = new Rect(10f, cy + 88f, card.width - 20f, 6f);
                DrawSolid(barBg, new Color(0.14f, 0.20f, 0.22f, 0.95f));
                if (ratio > 0f)
                {
                    DrawSolid(new Rect(barBg.x, barBg.y, barBg.width * ratio, barBg.height),
                        done ? GameColorSystem.UiPositive : GameColorSystem.UiArtifactAccent);
                }
            }
            GUI.EndScrollView();

            if (!string.IsNullOrEmpty(lastNotice))
                GUI.Label(new Rect(x + 14f, y + h - 28f, w - 28f, 22f), lastNotice, mutedStyle);
        }

        private void DrawSolid(Rect rect, Color color)
        {
            Color prev = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, whitePixel);
            GUI.color = prev;
        }

        private void DrawBorder(Rect rect, Color color, float thickness)
        {
            DrawSolid(new Rect(rect.x, rect.y, rect.width, thickness), color);
            DrawSolid(new Rect(rect.x, rect.yMax - thickness, rect.width, thickness), color);
            DrawSolid(new Rect(rect.x, rect.y, thickness, rect.height), color);
            DrawSolid(new Rect(rect.xMax - thickness, rect.y, thickness, rect.height), color);
        }
    }
}
