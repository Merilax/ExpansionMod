using System;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using ArchEmperorLib;
using System.Collections.Generic;

namespace ArchExpansionMod;

public class MachineDesignerUIPatch
{
	[HarmonyPostfix]
	[HarmonyPatch(typeof(MachineDesignerUI), nameof(MachineDesignerUI.Start))]
	private static void MachineDesignerUI_Start(MachineDesignerUI __instance)
	{
		GameObject sampleColorEdit = __instance.Paint_PaletteEditGp.transform.GetChild(0).gameObject;
		Vector3 tempPos = __instance.Paint_PaletteEditGp.transform.GetChild(6).localPosition;

		string[] btnNames = ["GLASS", "EXTRA 1", "EXTRA 2", "EXTRA 3"];
		for (int i = 0; i < 4; i++)
		{
			GameObject go = GameObject.Instantiate(original: sampleColorEdit, parent: __instance.Paint_PaletteEditGp.transform);
			go.transform.localPosition = new(tempPos.x, tempPos.y - (45 * (i + 1)), tempPos.z);
			Utils.RescaleUI(go);
			Button newBtn = go.GetComponent<Button>();
			newBtn.onClick.m_PersistentCalls.Clear();
			int temp = 7 + i;
			newBtn.onClick.AddListener((Action)(() => __instance.Paint_OpenMatSettings(temp)));
			go.GetComponentInChildren<TextMeshProUGUI>().text = btnNames[i];
		}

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
		ModMachineBuildManager.currentEditMaterialIndex = num - 7;
		if (num >= 7 && num <= 10)
		{
			__runOriginal = false;
			List<MaterialData> materialDatas = __instance.CurrentPaletteIsMain ? ModMachineBuildManager.customMachineDatas[0].mainMatData : ModMachineBuildManager.customMachineDatas[0].subMatData;
			MaterialData matData = materialDatas[num - 7];
			__instance._UI.Paint_RefreshMaterialSettingUI(matData);
			__instance.CurrentEditMaterial = matData;
		}
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(MachineDesignerMain), nameof(MachineDesignerMain.Paint_Copy))]
	private static void MachineDesignerMain_PaintCopy(MachineDesignerMain __instance)
	{
		ModMachineBuildManager.copiedMatData = __instance.CurrentPaletteIsMain ? ModMachineBuildManager.customMachineDatas[0].mainMatData : ModMachineBuildManager.customMachineDatas[0].subMatData;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(MachineDesignerMain), nameof(MachineDesignerMain.Paint_Paste))]
	private static void MachineDesignerMain_PaintPaste(MachineDesignerMain __instance)
	{
		if (ModMachineBuildManager.copiedMatData == null) return;
		if (__instance.CurrentPaletteIsMain)
		{
			var data = ModMachineBuildManager.customMachineDatas[0];
			data.mainMatData = ModMachineBuildManager.copiedMatData;
			ModMachineBuildManager.customMachineDatas[0] = data;
		}
		else
		{
			var data = ModMachineBuildManager.customMachineDatas[0];
			data.subMatData = ModMachineBuildManager.copiedMatData;
			ModMachineBuildManager.customMachineDatas[0] = data;
		}
	}

}