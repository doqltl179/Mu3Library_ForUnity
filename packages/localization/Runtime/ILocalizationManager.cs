using System;
using System.Collections.Generic;
using Mu3Library.Localization.Data;
using UnityEngine.Localization;

namespace Mu3Library.Localization
{
    public partial interface ILocalizationManager
    {
        public bool IsInitialized { get; }
        public bool IsInitializing { get; }
        public string InitializeError { get; }
        public Locale CurrentLocale { get; }

        /// <summary>
        /// Initializes the Localization package. The callback runs once the initialization is over,
        /// whether it succeeded or failed, and at once when it has already succeeded, so read
        /// <see cref="IsInitialized"/> in it before reading a string or an asset, or call
        /// <see cref="InitializeWithResult"/>.
        /// </summary>
        public void Initialize(Action callback = null);
        /// <summary>
        /// Initializes as <see cref="Initialize"/> does, and hands the callback whether the initialization
        /// succeeded and, when it failed, the error message.
        /// </summary>
        public void InitializeWithResult(Action<bool, string> callback);

        public string GetString(string tableName, string key);
        public void GetString(string tableName, string key, Action<string> callback);
        /// <summary>
        /// `EntryData` can be obtained from the generated code by LocalizationDataExporter.
        /// </summary>
        public string GetString(EntryData entryData);
        /// <summary>
        /// `EntryData` can be obtained from the generated code by LocalizationDataExporter.
        /// </summary>
        public void GetString(EntryData entryData, Action<string> callback);

        /// <summary>
        /// Loads the asset an AssetTable holds for the current locale, a font or a sprite that
        /// changes with the language. It goes through the Localization package's own
        /// AssetDatabase; null answers a missing table, entry, or settings.
        /// </summary>
        public void GetAsset<T>(string tableName, string key, Action<T> callback) where T : UnityEngine.Object;

        public IReadOnlyList<string> GetAllKeys(string tableName);

        public void ChangeLocaleToNative();
        public void ChangeLocaleWithEnglishName(string englishName);
        public void ChangeLocale(Locale locale);

        public void GetSelectedLocale(Action<Locale> callback);
        public IReadOnlyList<Locale> GetAvailableLocales();
    }
}
