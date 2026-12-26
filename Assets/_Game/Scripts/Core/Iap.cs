using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
#if OGA_IAP && (UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR)
using UnityEngine.Purchasing;
#endif

namespace OneGodArmy
{
    /// <summary>
    /// Off for now: the game ships on CrazyGames only, so the Google Play / App Store package (com.unity.purchasing)
    /// was removed to keep the web download small. To bring it back for phones: install com.unity.purchasing 5.6+
    /// and add the scripting define OGA_IAP. For CrazyGames, the same packs will be wired to its Xsolla payments
    /// once CrazyGames enables in-game purchases for the game.
    /// Real-money store (Google Play / App Store through Unity IAP 5). The web build has no store: CrazyGames only allows
    /// purchases by invitation, through its own payment provider, so <see cref="Supported"/> is false there and the
    /// shop hides the section. In the Editor Unity's fake store answers, so the whole flow can be tried without paying.
    /// Grant first, save, then confirm: an unconfirmed order comes back on the next launch, so nothing paid is lost,
    /// and every transaction id is remembered so a re-delivered order is never granted twice.
    /// </summary>
    public static class Iap
    {
        public enum Kind { Crystals, Starter, Patron }

        public class Pack
        {
            public string id, name, blurb, fallbackPrice;
            public Kind kind;
            public int crystals, gold;
            public bool OneTime => kind != Kind.Crystals;
        }

        /// <summary>The catalog. These ids must match the product ids made in Google Play Console / App Store Connect.</summary>
        public static readonly Pack[] Packs =
        {
            new Pack { id = "starter_pack", kind = Kind.Starter, name = "Starter Pack", blurb = "500 Crystals, 5,000 Gold and a Golden Armory. Once only!", crystals = 500, gold = 5000, fallbackPrice = "$2.99" },
            new Pack { id = "divine_patron", kind = Kind.Patron, name = "Divine Patron", blurb = "Every AD reward is free forever, no ads to watch. Plus 300 Crystals.", crystals = 300, fallbackPrice = "$4.99" },
            new Pack { id = "crystals_80", kind = Kind.Crystals, name = "Handful of Crystals", crystals = 80, fallbackPrice = "$0.99" },
            new Pack { id = "crystals_450", kind = Kind.Crystals, name = "Pouch of Crystals", crystals = 450, fallbackPrice = "$4.99" },
            new Pack { id = "crystals_1000", kind = Kind.Crystals, name = "Chest of Crystals", crystals = 1000, fallbackPrice = "$9.99" },
            new Pack { id = "crystals_2200", kind = Kind.Crystals, name = "Vault of Crystals", crystals = 2200, fallbackPrice = "$19.99" },
        };

        public static Pack Find(string id) => Packs.FirstOrDefault(p => p.id == id);

        /// <summary>Fires after a purchase was granted (pack, and the armory reward for the starter pack, else null).</summary>
        public static event Action<Pack, ChestReward> Granted;
        /// <summary>Fires when the store, its prices or a purchase state changed (the shop redraws).</summary>
        public static event Action Changed;

        public static bool Owns(string id) => Profile.Data.iapOwned != null && Profile.Data.iapOwned.Contains(id);
        public static bool Patron => Owns("divine_patron");
        public static bool Busy { get; private set; }

#if OGA_IAP && (UNITY_ANDROID || UNITY_IOS || UNITY_EDITOR)
        public static bool Supported => true;
        public static bool Ready { get; private set; }
        public static bool NeedsRestoreButton => Application.platform == RuntimePlatform.IPhonePlayer;

        static StoreController store;
        static bool started;

        public static async void Init()
        {
            if (started) return;
            started = true;
            try
            {
                store = UnityIAPServices.StoreController();
                // every event before Connect(): an order left from an earlier session can arrive the moment it connects
                store.OnStoreConnected += () => { };
                store.OnStoreDisconnected += d => { Ready = false; Debug.LogWarning("IAP store disconnected: " + d.Message); Changed?.Invoke(); };
                store.OnProductsFetched += p => { Ready = true; store.FetchPurchases(); Changed?.Invoke(); };
                store.OnProductsFetchFailed += f => { Debug.LogWarning("IAP products failed: " + f.FailureReason); Changed?.Invoke(); };
                store.OnPurchasePending += OnPending;
                store.OnPurchaseConfirmed += OnConfirmed;
                store.OnPurchaseFailed += f => { Busy = false; if (f.FailureReason != PurchaseFailureReason.UserCancelled) Profile.Notify("Purchase failed"); Changed?.Invoke(); };
                store.OnPurchaseDeferred += d => { Busy = false; Profile.Notify("Purchase waiting for approval"); Changed?.Invoke(); };
                store.OnPurchasesFetched += OnFetched;
                store.OnPurchasesFetchFailed += f => Debug.LogWarning("IAP purchases fetch failed: " + f.Message);
                store.OnCheckEntitlement += _ => { };
                await store.Connect();
                store.FetchProducts(Packs.Select(p => new ProductDefinition(p.id, p.OneTime ? ProductType.NonConsumable : ProductType.Consumable)).ToList());
            }
            catch (Exception e)
            {
                Debug.LogWarning("IAP setup failed: " + e.Message);
            }
        }

        public static string Price(Pack p)
        {
#if UNITY_EDITOR
            return p.fallbackPrice;   // the Editor's fake store prices everything at $0.01
#endif
            var prod = Ready ? store?.GetProductById(p.id) : null;
            return prod != null && prod.availableToPurchase && !string.IsNullOrEmpty(prod.metadata.localizedPriceString)
                ? prod.metadata.localizedPriceString : p.fallbackPrice;
        }

        public static void Buy(Pack p)
        {
            if (Busy) return;
            if (p.OneTime && Owns(p.id)) return;
            var prod = Ready ? store?.GetProductById(p.id) : null;
            if (prod == null || !prod.availableToPurchase) { Profile.Notify("The store is not available right now"); return; }
            Busy = true;
            Changed?.Invoke();
            store.PurchaseProduct(prod);
        }

        public static void Restore()
        {
            if (store == null) return;
            store.RestoreTransactions((ok, msg) => Profile.Notify(ok ? "Purchases restored" : "Restore failed"));
        }

        static void OnPending(PendingOrder order)
        {
            Busy = false;
            var d = Profile.Data;
            d.iapTx ??= new List<string>();
            string tx = order.Info?.TransactionID;
            bool seen = !string.IsNullOrEmpty(tx) && d.iapTx.Contains(tx);
            var granted = new List<(Pack, ChestReward)>();
            if (!seen)
            {
                foreach (var item in order.CartOrdered.Items())
                {
                    var pack = Find(item.Product.definition.id);
                    if (pack == null) continue;
                    if (pack.OneTime && Owns(pack.id)) continue;      // a one-time pack never pays out twice
                    granted.Add((pack, Grant(pack, item.Quantity)));
                }
                if (!string.IsNullOrEmpty(tx)) d.iapTx.Add(tx);
                if (d.iapTx.Count > 200) d.iapTx.RemoveRange(0, d.iapTx.Count - 200);
            }
            // save before confirming: an order is only acknowledged once its reward is on disk
            Profile.Save();
            store.ConfirmPurchase(order);
            foreach (var (pack, reward) in granted) Granted?.Invoke(pack, reward);
            Changed?.Invoke();
        }

        static void OnConfirmed(Order order)
        {
            if (order is FailedOrder f) Debug.LogWarning($"IAP confirm failed: {f.FailureReason} {f.Details}");
        }

        /// <summary>Owned one-time packs (a reinstall, another device) come back as owned without paying out again.</summary>
        static void OnFetched(Orders orders)
        {
            bool changed = false;
            foreach (var o in orders.ConfirmedOrders)
                foreach (var item in o.CartOrdered.Items())
                {
                    var pack = Find(item.Product.definition.id);
                    if (pack == null || !pack.OneTime || Owns(pack.id)) continue;
                    Profile.Data.iapOwned.Add(pack.id);
                    changed = true;
                }
            if (changed) { Profile.Save(); Changed?.Invoke(); }
        }
#else
        public static bool Supported => false;
        public static bool Ready => false;
        public static bool NeedsRestoreButton => false;
        public static void Init() { }
        public static string Price(Pack p) => p.fallbackPrice;
        public static void Buy(Pack p) { }
        public static void Restore() { }
#endif

        /// <summary>Pays out a pack. Public so the rule tests can check it without a store.</summary>
        public static ChestReward Grant(Pack p, int quantity = 1)
        {
            var d = Profile.Data;
            d.iapOwned ??= new List<string>();
            quantity = Mathf.Max(1, quantity);
            Profile.Add(Currency.Crystals, p.crystals * quantity);
            if (p.gold > 0) Profile.Add(Currency.Gold, p.gold * quantity);
            ChestReward reward = null;
            if (p.OneTime && !d.iapOwned.Contains(p.id)) d.iapOwned.Add(p.id);
            if (p.kind == Kind.Starter) reward = GearChests.Open(GearChests.Kinds[2]);
            d.iapSpentCents += quantity * Cents(p.fallbackPrice);
            Profile.Save();
            return reward;
        }

        static int Cents(string price) => decimal.TryParse(price.TrimStart('$'), System.Globalization.NumberStyles.Number, System.Globalization.CultureInfo.InvariantCulture, out var v) ? (int)(v * 100) : 0;
    }
}
