using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor.Localization;

namespace MagicVillageDash.Tests
{
    public sealed class LocalizationTests
    {
        [Test]
        public void EveryText_IsTranslatedInEveryLocale()
        {
            var locales = LocalizationEditorSettings.GetLocales().Select(l => l.Identifier.Code).ToList();
            var missing = new List<string>();

            foreach (var collection in LocalizationEditorSettings.GetStringTableCollections())
            foreach (var code in locales)
            {
                var table = collection.StringTables.FirstOrDefault(t => t.LocaleIdentifier.Code == code);
                if (table == null) { missing.Add($"{collection.TableCollectionName}: no {code} table"); continue; }

                foreach (var key in collection.SharedData.Entries)
                    if (string.IsNullOrWhiteSpace(table.GetEntry(key.Id)?.LocalizedValue))
                        missing.Add($"{collection.TableCollectionName}/{key.Key} [{code}]");
            }

            CollectionAssert.IsNotEmpty(locales);
            CollectionAssert.IsEmpty(missing);
        }
    }
}
