using System;
using System.Collections.Generic;

namespace SoloHero.Core.Economy
{
    /// <summary>D-187: how a store request ended, translated from the SDK's response codes.</summary>
    public enum StoreAnswer
    {
        Ok = 0,
        Cancelled = 1,

        /// <summary>The player is not signed in to the store app.</summary>
        NeedLogin = 2,

        /// <summary>The store app is missing or too old.</summary>
        NeedUpdate = 3,

        /// <summary>Bought before and not closed (consumed) yet.</summary>
        AlreadyOwned = 4,
        Failed = 5
    }

    /// <summary>D-187: what <see cref="StoreSession"/> is waiting for; one at a time.</summary>
    public enum StoreRequest
    {
        None = 0,
        Open = 1,

        /// <summary>The open purchases. The payment sheet's result arrives through the same callback (<see cref="Buy"/>).</summary>
        Purchases = 2,
        Products = 3,
        Buy = 4,
        Consume = 5,
        SilentSignIn = 6,
        SignIn = 7,
        Install = 8
    }

    /// <summary>D-187: the answers of one store client. A client that was replaced keeps its listener, which then ignores it.</summary>
    public interface IStoreListener
    {
        void OnPurchases(IReadOnlyList<StorePurchase> purchases);

        void OnProducts(IReadOnlyList<StoreProduct> products);

        void OnConsumed();

        /// <summary>
        /// <paramref name="request"/> is Open, Purchases (also for the payment sheet), Products or Consume - or None for
        /// "sign in" and "update the store app", which the SDK reports without saying what was asked.
        /// </summary>
        void OnFailed(StoreRequest request, StoreAnswer answer);
    }

    /// <summary>
    /// D-187: the store's SDK, one call per request and no logic of its own. Every answer arrives on the main thread -
    /// or never: <see cref="StoreSession"/> puts a time limit on each request.
    /// </summary>
    public interface IStoreClient
    {
        /// <summary>
        /// Drops the client before this one and starts connecting a new one. Requests may follow at once (they wait for
        /// the connection); a connection that worked says nothing, one that failed calls OnFailed(Open).
        /// </summary>
        void Open(IStoreListener listener);

        void Close();

        void QueryPurchases();

        void QueryProducts(IReadOnlyList<string> storeIds);

        /// <summary>Opens the payment sheet for one piece of the product.</summary>
        void Buy(string storeId);

        /// <summary>Closes a paid purchase this same client reported.</summary>
        void Consume(StorePurchase purchase);

        /// <summary>Signs in to the store app; <paramref name="silent"/> never shows a screen.</summary>
        void SignIn(bool silent, Action<StoreAnswer> onDone);

        /// <summary>Opens the store app's own install or update screen.</summary>
        void InstallStore(Action<StoreAnswer> onDone);
    }

    /// <summary>D-187: checks a purchase's signature and fields; <paramref name="token"/> is set only when it is good.</summary>
    public delegate bool PurchaseVerifier(StorePurchase purchase, IapProductDef def, out string token, out string reason);
}
