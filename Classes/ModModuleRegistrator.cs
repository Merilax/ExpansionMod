using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Localization.Settings;

namespace ArchExpansionMod;

public static class ModuleRegistrator
{
	public static List<List<ModuleList>> moduleLists = [
		[], // Armor
		[], // Heat
		[], // Gene
		[], // Detec
		[], // Thr
		[], // Ctrl
		[], // Sp
		[], // Wep
		[], // Joint
		[], // Orna
		[], // Frame Top
		[], // Frame Bottom
	];

	// public static List<string> translationAssetKeys = [];

	public static void PopulateModuleList()
	{
		for (int i = 0; i < 12; i++)
		{
			if (moduleLists[i].Count == 0) continue;

			if (i < 10)
			{
				var newArr = AllItemList.AllModuleList[i].ToList();
				foreach (var item in moduleLists[i])
				{
					newArr.Add(item);
					ModModuleLoader.partIsFrame.Add(item._name, false);
				}
				AllItemList.AllModuleList[i] = newArr.ToArray();
			}
			else
			{
				var newArr = AllItemList.AllFrameList[i - 10].ToList();
				foreach (var item in moduleLists[i])
				{
					newArr.Add(item);
					ModModuleLoader.partIsFrame.Add(item._name, true);
				}
				AllItemList.AllFrameList[i - 10] = newArr.ToArray();
			}
		}
	}

	public static void PopulateThumbnails()
	{
		foreach (var category in moduleLists)
		{
			foreach (var item in category)
			{
				Sprite sprite = Addressables.LoadAssetAsync<Sprite>("Sumb_" + item._name).WaitForCompletion();
				ModModuleLoader.thumbnails.Add(sprite);
			}
		}
	}

	public static void PopulateLocalization()
	{
		Plugin.LogInfo("Registering module translations...");
		var strDB = LocalizationSettings.Instance.GetStringDatabase();
		var tableChineseSimplified = strDB.GetTable("Shop", LocalizationSettings.AvailableLocales.Locales[0]);
		var tableChineseTraditional = strDB.GetTable("Shop", LocalizationSettings.AvailableLocales.Locales[1]);
		var tableEnglish = strDB.GetTable("Shop", LocalizationSettings.AvailableLocales.Locales[2]);
		var tableJapanese = strDB.GetTable("Shop", LocalizationSettings.AvailableLocales.Locales[3]);

		foreach (var modDef in ModBundleParser.loadedModDefs)
		{
			Plugin.LogDebug($"Translating bundle: {modDef.bundleName}");
			foreach (var table in modDef.translationTables)
			{
				if (table.isFrame)
				{
					if (!table.ID.StartsWith("afl_"))
						table.ID = "afl_" + table.ID;
				}
				else
				{
					if (!table.ID.StartsWith("mod_"))
						table.ID = "mod_" + table.ID;
				}
				Plugin.LogDebug($"- ID: {table.ID}");
				tableChineseSimplified.AddEntry(table.ID, table.SimplifiedChinese);
				tableChineseTraditional.AddEntry(table.ID, table.TraditionalChinese);
				tableEnglish.AddEntry(table.ID, table.English);
				tableJapanese.AddEntry(table.ID, table.Japanese);
			}
		}
	}
}