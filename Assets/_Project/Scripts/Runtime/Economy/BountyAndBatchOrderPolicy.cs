using System;
using System.Collections.Generic;
using System.Globalization;

namespace WhereTheSoundingsEnd.Economy
{
    public enum MaritimeOrderKind
    {
        Bounty,
        BatchOrder
    }

    public readonly struct MaritimeOrderDefinition
    {
        public readonly string OrderId;
        public readonly string Title;
        public readonly MaritimeOrderKind Kind;
        public readonly string TargetSpeciesKey;
        public readonly string TargetDisplayName;
        public readonly string RegionId;
        public readonly string BuyerName;
        public readonly int RequiredCount;
        public readonly float MinWeightKg;
        public readonly bool RequireLegal;
        public readonly bool RequireAberrant;
        public readonly long BaseRewardCents;
        public readonly long CompletionBonusCents;
        public readonly string Notes;

        public MaritimeOrderDefinition(
            string orderId,
            string title,
            MaritimeOrderKind kind,
            string targetSpeciesKey,
            string targetDisplayName,
            string regionId,
            string buyerName,
            int requiredCount,
            float minWeightKg,
            bool requireLegal,
            bool requireAberrant,
            long baseRewardCents,
            long completionBonusCents,
            string notes)
        {
            OrderId = orderId ?? string.Empty;
            Title = title ?? string.Empty;
            Kind = kind;
            TargetSpeciesKey = targetSpeciesKey ?? string.Empty;
            TargetDisplayName = targetDisplayName ?? string.Empty;
            RegionId = regionId ?? "greyhaven";
            BuyerName = buyerName ?? "Mara";
            RequiredCount = requiredCount < 1 ? 1 : requiredCount;
            MinWeightKg = (!float.IsNaN(minWeightKg) && !float.IsInfinity(minWeightKg) && minWeightKg > 0f) ? minWeightKg : 0f;
            RequireLegal = requireLegal;
            RequireAberrant = requireAberrant;
            BaseRewardCents = baseRewardCents < 0 ? 0 : baseRewardCents;
            CompletionBonusCents = completionBonusCents < 0 ? 0 : completionBonusCents;
            Notes = notes ?? string.Empty;
        }

        public long TotalPayoutCents
        {
            get
            {
                if (long.MaxValue - BaseRewardCents < CompletionBonusCents)
                    return long.MaxValue;
                return BaseRewardCents + CompletionBonusCents;
            }
        }
    }

    /// <summary>
    /// Pure deterministic catalog and fulfillment math for maritime bounties
    /// (single trophy/rare specimens) and batch orders (bulk market deliveries).
    /// </summary>
    public static class BountyAndBatchOrderPolicy
    {
        public static readonly MaritimeOrderDefinition[] Orders =
        {
            // === FISH BOUNTIES (5 Trophy / Rare Targets) ===
            new MaritimeOrderDefinition(
                "bounty.cod.heavy_bull",
                "Heavy Harbour Cod",
                MaritimeOrderKind.Bounty,
                "cod",
                "Atlantic Cod",
                "greyhaven",
                "Mara",
                1,
                8.5f,
                true,
                false,
                6500,
                2500,
                "Quay kitchen wants one prime heavy cod caught clean inside coastal water."),
            new MaritimeOrderDefinition(
                "bounty.rockfish.split_reef",
                "Split-Reef Redfish",
                MaritimeOrderKind.Bounty,
                "rockfish",
                "Rockfish",
                "the_shallows",
                "Mara",
                1,
                4.2f,
                true,
                false,
                8500,
                3000,
                "Large crimson rockfish off the rocky shelf edge; handle carefully for scale weight."),
            new MaritimeOrderDefinition(
                "bounty.lobster.blackrock",
                "Basalt-Crest Lobster",
                MaritimeOrderKind.Bounty,
                "lobster",
                "Lobster",
                "blackrock_reach",
                "Harbour Inn",
                1,
                3.0f,
                true,
                false,
                11500,
                4000,
                "Hard-shell dark lobster from exposed Blackrock Reach ledges."),
            new MaritimeOrderDefinition(
                "bounty.squid.pale_mantle",
                "Pale-Mantle Squid",
                MaritimeOrderKind.Bounty,
                "squid",
                "Deep-Water Squid",
                "the_outer_shoals",
                "Village Doctor",
                1,
                5.0f,
                false,
                false,
                14500,
                5500,
                "Intact cold-water cephalopod brought in from beyond the outer marker."),
            new MaritimeOrderDefinition(
                "bounty.aberrant.pale_eye",
                "Pale-Eyed Specimen",
                MaritimeOrderKind.Bounty,
                "aberrant",
                "Aberrant Fish",
                "the_hollow_trench",
                "Village Doctor",
                1,
                2.0f,
                false,
                true,
                22000,
                10000,
                "Sealed anomalous catch showing cold pale-cyan markings. Keep isolated from edible stock."),

            // === BATCH ORDERS (5 Bulk Commercial Deliveries) ===
            new MaritimeOrderDefinition(
                "batch.herring.bait_crate",
                "Herring Bait Crate",
                MaritimeOrderKind.BatchOrder,
                "herring",
                "Herring",
                "greyhaven",
                "Inez",
                6,
                0f,
                true,
                false,
                7200,
                2800,
                "Bulk silver herring lot to cut fresh bait strips for the morning fleet."),
            new MaritimeOrderDefinition(
                "batch.cod.salting_run",
                "Salting Shed Cod Lot",
                MaritimeOrderKind.BatchOrder,
                "cod",
                "Cod",
                "the_shallows",
                "Mara",
                5,
                0f,
                true,
                false,
                13500,
                4500,
                "Five legal cod for the smokehouse barrels before the next fog bank settles."),
            new MaritimeOrderDefinition(
                "batch.kelp.drying_rack",
                "Coastal Kelp Bundle",
                MaritimeOrderKind.BatchOrder,
                "kelp",
                "Kelp",
                "the_shallows",
                "Inez",
                4,
                0f,
                false,
                false,
                4800,
                1600,
                "Four wet kelp fronds for packing crates and cooling morning catches."),
            new MaritimeOrderDefinition(
                "batch.rockfish.market_box",
                "Reef Rockfish Box",
                MaritimeOrderKind.BatchOrder,
                "rockfish",
                "Rockfish",
                "blackrock_reach",
                "Mara",
                3,
                0f,
                true,
                false,
                15000,
                5000,
                "Three matched rockfish packed flat for mainland ferry pickup."),
            new MaritimeOrderDefinition(
                "batch.lobster.inn_order",
                "Harbour Inn Pot Order",
                MaritimeOrderKind.BatchOrder,
                "lobster",
                "Lobster",
                "the_outer_shoals",
                "Harbour Inn",
                3,
                0f,
                true,
                false,
                21000,
                7500,
                "Three fresh cold-water lobsters delivered whole before supper service.")
        };

        public static List<MaritimeOrderDefinition> GetByKind(MaritimeOrderKind kind)
        {
            List<MaritimeOrderDefinition> list = new List<MaritimeOrderDefinition>();
            for (int i = 0; i < Orders.Length; i++)
            {
                if (Orders[i].Kind == kind)
                    list.Add(Orders[i]);
            }
            return list;
        }

        public static bool TryGetById(string orderId, out MaritimeOrderDefinition order)
        {
            order = default(MaritimeOrderDefinition);
            if (string.IsNullOrWhiteSpace(orderId)) return false;

            string trimmed = orderId.Trim();
            for (int i = 0; i < Orders.Length; i++)
            {
                if (string.Equals(Orders[i].OrderId, trimmed, StringComparison.OrdinalIgnoreCase))
                {
                    order = Orders[i];
                    return true;
                }
            }
            return false;
        }

        public static bool MatchesCatch(
            MaritimeOrderDefinition order,
            string regionId,
            string itemIdOrName,
            float weightKg,
            bool isLegal,
            bool isAberrant)
        {
            if (string.IsNullOrWhiteSpace(regionId) ||
                !string.Equals(regionId.Trim(), order.RegionId, StringComparison.OrdinalIgnoreCase))
                return false;

            return MatchesCatch(order, itemIdOrName, weightKg, isLegal, isAberrant);
        }

        public static bool MatchesCatch(
            MaritimeOrderDefinition order,
            string itemIdOrName,
            float weightKg,
            bool isLegal,
            bool isAberrant)
        {
            if (string.IsNullOrWhiteSpace(itemIdOrName)) return false;
            if (order.RequireLegal && !isLegal) return false;
            if (order.RequireAberrant && !isAberrant) return false;

            float safeWeight = (!float.IsNaN(weightKg) && !float.IsInfinity(weightKg) && weightKg > 0f) ? weightKg : 0f;
            if (order.MinWeightKg > 0f && safeWeight < order.MinWeightKg)
                return false;

            string key = itemIdOrName.Trim().ToLowerInvariant();
            string target = order.TargetSpeciesKey.Trim().ToLowerInvariant();
            return key.Contains(target);
        }

        public static float CalculateProgressRatio(int deliveredCount, int requiredCount)
        {
            if (requiredCount <= 0 || deliveredCount <= 0) return 0f;
            if (deliveredCount >= requiredCount) return 1f;
            return (float)deliveredCount / requiredCount;
        }

        public static long CalculateOrderPayoutCents(MaritimeOrderDefinition order, int deliveredCount)
        {
            if (deliveredCount <= 0) return 0L;
            if (deliveredCount >= order.RequiredCount) return order.TotalPayoutCents;

            // Partial delivery pays pro-rated base reward without completion bonus.
            decimal ratio = (decimal)deliveredCount / order.RequiredCount;
            try
            {
                long partial = (long)Math.Floor(order.BaseRewardCents * ratio);
                return partial < 0L ? 0L : partial;
            }
            catch (OverflowException)
            {
                return order.BaseRewardCents;
            }
        }

        public static string FormatOrderPayout(MaritimeOrderDefinition order)
        {
            decimal total = order.TotalPayoutCents / 100m;
            return "$" + total.ToString("0.00", CultureInfo.InvariantCulture);
        }

        public static string FormatOrderRequirement(MaritimeOrderDefinition order)
        {
            string weightPart = order.MinWeightKg > 0f
                ? " (" + order.MinWeightKg.ToString("0.0", CultureInfo.InvariantCulture) + " kg+)"
                : string.Empty;
            string flags = order.RequireAberrant
                ? " · ABERRANT"
                : (order.RequireLegal ? " · LEGAL" : string.Empty);
            return order.RequiredCount + "x " + order.TargetDisplayName + weightPart + flags;
        }
    }
}
