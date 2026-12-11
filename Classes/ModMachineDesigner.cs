using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace ArchExpansionMod;

public class ModMachineDesignerUI
{
	[HarmonyPostfix]
	[HarmonyPatch(typeof(MachineDesignerUI), nameof(MachineDesignerUI.Start))]
	public static void MachineDesignerUI_Start(MachineDesignerUI __instance)
	{
		// Enable module list paging

		__instance.Install_PageNumber.gameObject.active = true;
		__instance.Install_NextAndPrev[0].gameObject.active = true;
		__instance.Install_NextAndPrev[1].gameObject.active = true;

		// Create extra Paint buttons

		GameObject sampleColorEdit = __instance.Paint_PaletteEditGp.transform.GetChild(6).gameObject;
		Vector3 tempPos = __instance.Paint_PaletteEditGp.transform.GetChild(6).localPosition;

		string[] btnNames = ["GLASS", "EXTRA 1", "EXTRA 2", "EXTRA 3"];
		List<Button> buttons = [];
		for (int i = 0; i < btnNames.Length; i++)
		{
			GameObject go = GameObject.Instantiate(original: sampleColorEdit, parent: __instance.Paint_PaletteEditGp.transform);
			go.transform.localPosition = new(tempPos.x, tempPos.y - (45 * (i + 1)), tempPos.z);
			ArchEmperorLib.Utils.RescaleUI(go);
			Button newBtn = go.GetComponent<Button>();
			newBtn.onClick.m_PersistentCalls.Clear();
			int temp = 7 + i;
			newBtn.onClick.AddListener((Action)(() => __instance.Paint_OpenMatSettings(temp)));
			go.GetComponentInChildren<TextMeshProUGUI>().text = btnNames[i];

			buttons.Add(newBtn);
		}

		for (int i = 0; i < buttons.Count; i++)
		{
			var btn = buttons[i].GetComponent<Button>();
			if (i == 0)
				ArchEmperorLib.Utils.SetUINavigation(btn, new() { up = __instance.Paint_PaletteEditGp.transform.GetChild(6).GetComponent<Button>(), down = buttons[i + 1] });
			else if (i == btnNames.Length - 1)
				ArchEmperorLib.Utils.SetUINavigation(btn, new() { up = buttons[i - 1], down = __instance.Paint_PaletteEditGp.transform.GetChild(7).GetComponent<Button>() });
			else
				ArchEmperorLib.Utils.SetUINavigation(btn, new() { up = buttons[i - 1], down = buttons[i + 1] });
		}

		Navigation nav = __instance.Paint_PaletteEditGp.transform.GetChild(6).GetComponent<Button>().navigation;
		nav.selectOnDown = buttons[0];
		__instance.Paint_PaletteEditGp.transform.GetChild(6).GetComponent<Button>().navigation = nav;
		nav = __instance.Paint_PaletteEditGp.transform.GetChild(7).GetComponent<Button>().navigation;
		nav.selectOnUp = buttons[^1];
		__instance.Paint_PaletteEditGp.transform.GetChild(7).GetComponent<Button>().navigation = nav;

		tempPos = __instance.Paint_PaletteEditGp.transform.GetChild(7).localPosition;
		__instance.Paint_PaletteEditGp.transform.GetChild(7).localPosition = new(tempPos.x, tempPos.y - (45 * 4), tempPos.z);
		tempPos = __instance.Paint_PaletteEditGp.transform.GetChild(8).localPosition;
		__instance.Paint_PaletteEditGp.transform.GetChild(8).localPosition = new(tempPos.x, tempPos.y - (45 * 4), tempPos.z);
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(MachineDesignerUI), nameof(MachineDesignerUI.Paint_OpenMatSettings))]
	public static void MachineDesignerUI_OpenMatSettings(MachineDesignerUI __instance, int MatNum, ref bool __runOriginal)
	{
		if (MatNum > 6)
		{
			__runOriginal = false;
			__instance.Paint_MatSetting_Sectors[1].active = true; // Metallic
			__instance.Paint_MatSetting_Sectors[2].active = true; // Pearl (for glass, smoothness)
			__instance.Paint_MatSetting_Sectors[2].transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = "SMOOTHNESS";
			__instance.Paint_MatSetting_Sectors[3].active = MatNum != 7; // Matte
		}
		else
			__instance.Paint_MatSetting_Sectors[2].transform.GetChild(0).GetComponent<TextMeshProUGUI>().text = "PEARL";
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(ModuleDataDef), nameof(ModuleDataDef.GetDescription))]
	public static void ModuleDataDef_GetDescription(ModuleDataDef __instance, ref string __result)
	{
		if (ModBundleParser.IsValidPrefix(__instance._DescriptionPrefix))
			__result = $"[ From: ] {__instance._DescriptionPrefix[..^1]}\n\n" + __result;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(MachineDesignerUI), nameof(MachineDesignerUI.Paint_RefreshMaterialData))]
	private static void MachineDesignerUI_Paint_RefreshMaterialData_Pre(MaterialData md)
	{
		if (md == null) Plugin.Log.LogWarning("This is a vanilla bug, do not report.");
	}
	[HarmonyPostfix]
	[HarmonyPatch(typeof(MachineDesignerUI), nameof(MachineDesignerUI.Paint_RefreshMaterialData))]
	private static void MachineDesignerUI_Paint_RefreshMaterialData_Post(MachineDesignerUI __instance, MaterialData md)
	{
		if (ModMachineBuild.currentEditMaterialIndex < 0) return;
		int playerId = OnlineHelper.myPlayerID;
		List<MaterialData> materialDatas = __instance.MDM.CurrentPaletteIsMain ? ModMachineBuild.customMachineDatas[playerId].mainMatData : ModMachineBuild.customMachineDatas[playerId].subMatData;

		ModMachineBuild.CopyMatData(md, materialDatas[ModMachineBuild.currentEditMaterialIndex]);

		if (playerId == OnlineHelper.myPlayerID || playerId == -1) ModMachineBuild.myCustomData = ModMachineBuild.customMachineDatas[playerId];
	}
}

public class ModMachineDesigner
{
	[HarmonyPrefix]
	[HarmonyPatch(typeof(MachineDesignerMain._ModuleLoader_d__86), nameof(MachineDesignerMain._ModuleLoader_d__86.MoveNext))]
	public static void ModuleLoader(MachineDesignerMain._ModuleLoader_d__86 __instance, ref bool __runOriginal, ref bool __result)
	{
		Plugin.LogDebug("ModuleLoader: " + __instance.path);
		if (ModBundleParser.IsValidPrefix(__instance.path))
		{
			if (__instance.__1__state == 1 && __instance._handle_5__2.IsValid() && __instance._handle_5__2.Status == UnityEngine.ResourceManagement.AsyncOperations.AsyncOperationStatus.Succeeded)
			{
				GameObject module = __instance._handle_5__2.Result;
				ModModuleLoader.SetupModule(module, __instance.path);
			}
		}
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(MachineDesignerMain), nameof(MachineDesignerMain.Paint_StartMaterialEdit))]
	public static void MachineDesignerMain_StartMaterialEdit(MachineDesignerMain __instance, int num, ref bool __runOriginal)
	{
		int playerId = OnlineHelper.myPlayerID;
		ModMachineBuild.currentEditMaterialIndex = num - 7;
		if (num >= 7 && num <= 10)
		{
			__runOriginal = false;
			List<MaterialData> materialDatas = __instance.CurrentPaletteIsMain ? ModMachineBuild.customMachineDatas[playerId].mainMatData : ModMachineBuild.customMachineDatas[playerId].subMatData;
			MaterialData matData = materialDatas[num - 7];
			__instance._UI.Paint_RefreshMaterialSettingUI(matData);
			__instance.CurrentEditMaterial = matData;
		}
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(MachineDesignerMain), nameof(MachineDesignerMain.Paint_Copy))]
	private static void MachineDesignerMain_PaintCopy(MachineDesignerMain __instance)
	{
		int playerId = OnlineHelper.myPlayerID;
		ModMachineBuild.copiedMatData = __instance.CurrentPaletteIsMain ? ModMachineBuild.customMachineDatas[playerId].mainMatData : ModMachineBuild.customMachineDatas[playerId].subMatData;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(MachineDesignerMain), nameof(MachineDesignerMain.Paint_Paste))]
	private static void MachineDesignerMain_PaintPaste(MachineDesignerMain __instance)
	{
		int playerId = OnlineHelper.myPlayerID;
		if (ModMachineBuild.copiedMatData == null) return;
		if (__instance.CurrentPaletteIsMain)
		{
			var data = ModMachineBuild.customMachineDatas[playerId];
			data.mainMatData = ModMachineBuild.copiedMatData;
			ModMachineBuild.customMachineDatas[playerId] = data;
		}
		else
		{
			var data = ModMachineBuild.customMachineDatas[playerId];
			data.subMatData = ModMachineBuild.copiedMatData;
			ModMachineBuild.customMachineDatas[playerId] = data;
		}

		if (playerId == OnlineHelper.myPlayerID || playerId == -1) ModMachineBuild.myCustomData = ModMachineBuild.customMachineDatas[playerId];
	}
}