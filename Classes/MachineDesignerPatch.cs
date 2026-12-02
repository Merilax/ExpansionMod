using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace ArchExpansionMod;

public class MachineDesignerUIPatch
{
	[HarmonyPostfix]
	[HarmonyPatch(typeof(MachineDesignerUI), nameof(MachineDesignerUI.Start))]
	private static void MachineDesignerUI_Start(MachineDesignerUI __instance)
	{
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

	[HarmonyPrefix]
	[HarmonyPatch(typeof(MachineDesignerMain), nameof(MachineDesignerMain.Paint_StartMaterialEdit))]
	public static void MachineDesignerMain_StartMaterialEdit(MachineDesignerMain __instance, int num, ref bool __runOriginal)
	{
		int playerId = OnlineHelper.myPlayerID;
		ModMachineBuildManager.currentEditMaterialIndex = num - 7;
		if (num >= 7 && num <= 10)
		{
			__runOriginal = false;
			List<MaterialData> materialDatas = __instance.CurrentPaletteIsMain ? ModMachineBuildManager.customMachineDatas[playerId].mainMatData : ModMachineBuildManager.customMachineDatas[playerId].subMatData;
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
		ModMachineBuildManager.copiedMatData = __instance.CurrentPaletteIsMain ? ModMachineBuildManager.customMachineDatas[playerId].mainMatData : ModMachineBuildManager.customMachineDatas[playerId].subMatData;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(MachineDesignerMain), nameof(MachineDesignerMain.Paint_Paste))]
	private static void MachineDesignerMain_PaintPaste(MachineDesignerMain __instance)
	{
		int playerId = OnlineHelper.myPlayerID;
		if (ModMachineBuildManager.copiedMatData == null) return;
		if (__instance.CurrentPaletteIsMain)
		{
			var data = ModMachineBuildManager.customMachineDatas[playerId];
			data.mainMatData = ModMachineBuildManager.copiedMatData;
			ModMachineBuildManager.customMachineDatas[playerId] = data;
		}
		else
		{
			var data = ModMachineBuildManager.customMachineDatas[playerId];
			data.subMatData = ModMachineBuildManager.copiedMatData;
			ModMachineBuildManager.customMachineDatas[playerId] = data;
		}

		if (playerId == OnlineHelper.myPlayerID || playerId == -1) ModMachineBuildManager.myCustomData = ModMachineBuildManager.customMachineDatas[playerId];
	}
}