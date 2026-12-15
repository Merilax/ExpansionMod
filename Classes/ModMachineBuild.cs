using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using HarmonyLib;
using UnityEngine;
using UnityEngine.VFX;

namespace ArchExpansionMod;

public class ModMachineBuild
{
	public struct CustomMachineData
	{
		public int version = 1;
		public bool usesBundles = false;
		[JsonIgnore] public Material[] mainMaterials = [null, null, null, null];
		[JsonIgnore] public Material[] subMaterials = [null, null, null, null];
		public List<MaterialData> mainMatData = [new(), new(), new(), new()];
		public List<MaterialData> subMatData = [new(), new(), new(), new()];

		public CustomMachineData()
		{
			string[] matNames = ["M_Glass", "M_Extra1", "M_Extra2", "M_Extra3", "S_Glass", "S_Extra1", "S_Extra2", "S_Extra3"];
			for (int i = 0; i < 4; i++)
			{
				mainMaterials[i] = new(Plugin.assets.LoadAsset<Material>(matNames[i])) { hideFlags = HideFlags.DontUnloadUnusedAsset };
				subMaterials[i] = new(Plugin.assets.LoadAsset<Material>(matNames[i + 4])) { hideFlags = HideFlags.DontUnloadUnusedAsset };
				if (i == 0) continue;
				mainMaterials[i].shader = mechShader;
				mainMaterials[i].SetFloat("_MetallicPow", 0f);
				subMaterials[i].shader = mechShader;
				subMaterials[i].SetFloat("_MetallicPow", 0f);
			}
		}
	}
	public struct CustomMachineDataNetwork()
	{
		public List<string> m = ["", "", "", ""];
		public List<string> s = ["", "", "", ""];
	}

	public static Shader mechShader;
	public static List<MaterialData> copiedMatData = null;
	public static CustomMachineData myCustomData = new();
	public static Dictionary<int, CustomMachineData> customMachineDatas = new() { { 0, new() }, { 1, new() }, { 2, new() }, { 3, new() }, { 4, new() }, { 5, new() } };
	public static int currentEditMaterialIndex = -1;

	private static bool setShaderOnce = true;
	public static void SetMechShader(Shader shader)
	{
		if (!setShaderOnce) return;

		mechShader = shader;

		setShaderOnce = false;
	}

	public static CustomMachineData ConstructDataFromNetwork(CustomMachineDataNetwork netData)
	{
		var data = new CustomMachineData();

		for (int i = 0; i < netData.m.Count; i++)
		{
			var mat = netData.m[i].Split("|");

			MaterialData matData = new()
			{
				_color = ArchExpansionMod.Utils.ParseString2Color(mat[0]),
				_mat = float.Parse(mat[1]),
				_metallic = float.Parse(mat[2]),
				_pearl = float.Parse(mat[3])
			};

			data.mainMatData[i] = matData;
		}
		for (int i = 0; i < netData.s.Count; i++)
		{
			var mat = netData.s[i].Split("|");

			MaterialData matData = new()
			{
				_color = ArchExpansionMod.Utils.ParseString2Color(mat[0]),
				_mat = float.Parse(mat[1]),
				_metallic = float.Parse(mat[2]),
				_pearl = float.Parse(mat[3])
			};

			data.subMatData[i] = matData;
		}

		return data;
	}
	public static CustomMachineDataNetwork ConstructNetworkData(CustomMachineData data)
	{
		var netData = new CustomMachineDataNetwork();

		for (int i = 0; i < data.mainMatData.Count; i++)
		{
			MaterialData mat = data.mainMatData[i];
			string color = Utils.ParseColor2String(mat._color);
			netData.m[i] = $"{color}|{mat._mat}|{mat._metallic}|{mat._pearl}";
		}
		for (int i = 0; i < data.subMatData.Count; i++)
		{
			MaterialData mat = data.subMatData[i];
			string color = Utils.ParseColor2String(mat._color);
			netData.s[i] = $"{color}|{mat._mat}|{mat._metallic}|{mat._pearl}";
		}

		return netData;
	}

	public static void SetCustomData(int playerId, string data)
	{
		Plugin.LogInfo("Updating CustomData for player ID: " + playerId);
		try
		{
			CustomMachineDataNetwork customData = JsonSerializer.Deserialize<CustomMachineDataNetwork>(data, Plugin.jsonIndentedOptions);
			UpdateCustomMachineData(customData, playerId);
		}
		catch (System.Exception ex)
		{
			Plugin.LogError("Failed to parse CustomMachineData from an online peer:");
			Plugin.LogError(ex);
		}
	}

	private static void UpdateCustomMachineData(CustomMachineData data, int playerId = -1)
	{
		if (playerId == -1) playerId = OnlineHelper.myPlayerID;
		if (data.version < 1) data.version = 1; // Test upgrader
		customMachineDatas[playerId] = data;
		if (playerId == OnlineHelper.myPlayerID || playerId == -1) myCustomData = data;
	}
	private static void UpdateCustomMachineData(CustomMachineDataNetwork netData, int playerId = -1)
	{
		if (playerId == -1) playerId = OnlineHelper.myPlayerID;
		CustomMachineData data = ConstructDataFromNetwork(netData);
		customMachineDatas[playerId] = data;
		if (playerId == OnlineHelper.myPlayerID || playerId == -1) myCustomData = data;
	}

	private static void ReassignMaterials(Renderer Ren, bool IsSub, int playerId, Il2CppSystem.Collections.Generic.List<Material> premadeArray = null)
	{
		var myCustomData = customMachineDatas[playerId];
		Material[] customMats = IsSub ? myCustomData.subMaterials : myCustomData.mainMaterials;
		Il2CppSystem.Collections.Generic.List<Material> newMats = new(Ren.sharedMaterials.Count);

		for (int i = 0; i < Ren.sharedMaterials.Count; i++)
		{
			Material mat = Ren.sharedMaterials[i];
			if (mat.name.Contains("Error") && premadeArray != null)
			{
				mat = premadeArray[i];
			}
			else
				for (int j = 0; j < customMats.Length; j++)
				{
					if (mat.name.Contains(customMats[j].name[2..]))
					{
						mat = customMats[j]; break;
					}
				}
			newMats.Add(mat);
		}

		Ren.SetSharedMaterials(newMats);
	}

	public static void CopyMatData(MaterialData source, MaterialData target)
	{
		target._color = source._color;
		target._metallic = source._metallic;
		target._pearl = source._pearl;
		target._mat = source._mat;
		target._dirt = source._dirt;
		target._rust = source._rust;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(BuildMachine._ExecuteBuildMachine_Q_d__48), nameof(BuildMachine._ExecuteBuildMachine_Q_d__48.MoveNext))]
	private static void OnExecuteBuildMachine_Pre1(BuildMachine._ExecuteBuildMachine_Q_d__48 __instance)
	{
		if (__instance.__1__state != 0) return;
		OnLoadMachine(__instance.__4__this.FileName, __instance.__4__this);
	}
	[HarmonyPrefix]
	[HarmonyPatch(typeof(BuildMachine._ExecuteBuildMachine_Q_d__49), nameof(BuildMachine._ExecuteBuildMachine_Q_d__49.MoveNext))]
	private static void OnExecuteBuildMachine_Pre2(BuildMachine._ExecuteBuildMachine_Q_d__49 __instance)
	{
		if (__instance.__1__state == 0)
			OnLoadMachine(__instance.__4__this.FileName, __instance.__4__this);

		if (__instance.__1__state == 4)
		{
			ModModuleLoader.ReplaceAssets(__instance.__4__this.BuildFrame_T.gameObject, __instance.__4__this.BuildFrame_T._ModuleData);
			ModModuleLoader.ReplaceAssets(__instance.__4__this.BuildFrame_B.gameObject, __instance.__4__this.BuildFrame_B._ModuleData);
		}
	}

	private static void OnLoadMachine(string FileName, BuildMachine build = null)
	{
		Plugin.LogInfo("Loading mech data: " + FileName);
		if (FileName.StartsWith("Machine"))
		{
			string slotNum = FileName[11..14];

			if (File.Exists(Path.Combine(Plugin.CUSTOM_MACHINE_PATH, $"Arc{slotNum}", $"Arc{slotNum}.json")))
			{
				string stream = File.ReadAllText(Path.Combine(Plugin.CUSTOM_MACHINE_PATH, $"Arc{slotNum}", $"Arc{slotNum}.json"));
				CustomMachineData data = JsonSerializer.Deserialize<CustomMachineData>(stream, Plugin.jsonInlineOptions);
				UpdateCustomMachineData(data, OnlineHelper.myPlayerID);
			}
			else
			{
				OnSaveMachine(FileName);
			}
		}
		else
		{
			if (FileName.StartsWith("ArchExp_"))
			{
				// TODO custom materials are deleted after NPCs unload
			}
			else
			{
				// for (int i = 1; i < 6; i++)
				// 	if (MaterialPooler.ins.customMachineDatas[i].mainMaterials[0] == null)
				// 		MaterialPooler.ins.customMachineDatas[i] = new();
			}
		}
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(BuildMachine), nameof(BuildMachine.SaveBuildData))]
	public static void OnSaveMachine(string FileName)
	{
		string slotNum = FileName[11..14];
		string json = JsonSerializer.Serialize(customMachineDatas[OnlineHelper.myPlayerID], Plugin.jsonIndentedOptions);

		Directory.CreateDirectory(Path.Combine(Plugin.CUSTOM_MACHINE_PATH, $"Arc{slotNum}"));

		File.WriteAllText(Path.Combine(Plugin.CUSTOM_MACHINE_PATH, $"Arc{slotNum}", $"Arc{slotNum}.json"), json);
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(BuildMachine), nameof(BuildMachine.RefreshMats))]
	private static void BuildMachine_RefreshMats(BuildMachine __instance, bool IsMain)
	{
		int playerId = OnlineHelper.myPlayerID;
		if (NetworkManager.ins != null && NetworkManager.ins.curGameMode != NetworkManager.NetworkGameMode.offline)
			playerId = __instance.MachineRoot.GetComponent<StatusManager>()._sync?.playerID - 1 ?? OnlineHelper.myPlayerID;

		var customMachineData = customMachineDatas[playerId];
		List<MaterialData> materialDatas = IsMain ? customMachineData.mainMatData : customMachineData.subMatData;
		Material[] materials = IsMain ? customMachineData.mainMaterials : customMachineData.subMaterials;
		for (int i = 0; i < 4; i++)
		{
			__instance.RefreshCompositeMechShader(materials[i], materialDatas[i], materialDatas[i]._color);
		}

		if (playerId == OnlineHelper.myPlayerID || playerId == -1) myCustomData = customMachineData;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(BuildMachine), nameof(BuildMachine.RefreshCompositeMechShader))]
	private static void BuildMachine_RefreshCompositeMechShader(Material m, MaterialData md, ref bool __runOriginal)
	{
		if (m == null) { Plugin.LogWarning("ERR: No shader"); return; }
		if (m.shader.name != "Shader Graphs/CompositeMechShader")
		{
			__runOriginal = false;
			m.SetVector("_BaseColor", md._color);
			m.SetFloat("_Metallic", md._metallic);
			m.SetFloat("_Smoothness", md._pearl);
		}
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(BuildMachine), nameof(BuildMachine.SetPalette))]
	private static void BuildMachine_SetPalette(BuildMachine __instance, Renderer Ren, bool IsSub)
	{
		if (Ren == null) return;
		if (Ren.TryGetComponent<VisualEffect>(out var vfx)) return;

		int playerId = OnlineHelper.myPlayerID;
		if (NetworkManager.ins != null && NetworkManager.ins.curGameMode != NetworkManager.NetworkGameMode.offline)
			playerId = __instance.MachineRoot.GetComponent<StatusManager>()._sync?.playerID - 1 ?? OnlineHelper.myPlayerID;

		ReassignMaterials(Ren, IsSub, playerId);
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(BuildMachine), nameof(BuildMachine.Preview_InitMaterial))]
	private static void BuildMachine_Preview_InitMaterial(BuildMachine __instance)
	{
		int playerId = OnlineHelper.myPlayerID;
		if (NetworkManager.ins != null && NetworkManager.ins.curGameMode != NetworkManager.NetworkGameMode.offline)
			playerId = __instance.MachineRoot.GetComponent<StatusManager>()._sync?.playerID - 1 ?? OnlineHelper.myPlayerID;

		var customMachineData = customMachineDatas[playerId];
		List<MaterialData> materialDatas = customMachineData.mainMatData;
		Material[] materials = customMachineData.mainMaterials;
		for (int i = 0; i < 4; i++)
			__instance.RefreshCompositeMechShader(materials[i], materialDatas[i], materialDatas[i]._color);
		materialDatas = customMachineData.subMatData;
		materials = customMachineData.subMaterials;
		for (int i = 0; i < 4; i++)
			__instance.RefreshCompositeMechShader(materials[i], materialDatas[i], materialDatas[i]._color);

		if (playerId == OnlineHelper.myPlayerID || playerId == -1) myCustomData = customMachineData;
	}

	private static Dictionary<int, Il2CppSystem.Collections.Generic.List<Material>> recoveredRendererMaterials = [];
	[HarmonyPrefix]
	[HarmonyPatch(typeof(BuildMachine), nameof(BuildMachine.Preview_SetMaterial))] // WARN: IsSecret is not accounted for.
	private static void BuildMachine_Preview_SetMaterial_Pre(BuildMachine __instance, Transform root)
	{
		recoveredRendererMaterials.Clear();

		int playerId = OnlineHelper.myPlayerID;
		if (NetworkManager.ins != null && NetworkManager.ins.curGameMode != NetworkManager.NetworkGameMode.offline)
			playerId = __instance.MachineRoot.GetComponent<StatusManager>()._sync?.playerID - 1 ?? OnlineHelper.myPlayerID;

		var renders = root.GetComponentsInChildren<Renderer>();
		foreach (var render in renders)
		{
			if (render == null) continue;
			if (render.TryGetComponent<VisualEffect>(out var vfx)) continue;

			bool IsSub = MyUtility.GetModuleDataInParent(render.transform)._SubPalette;
			Material[] customMats = IsSub ? customMachineDatas[playerId].subMaterials : customMachineDatas[playerId].mainMaterials;

			Il2CppSystem.Collections.Generic.List<Material> mats = new(render.materials.Length);
			foreach (var mat in render.materials)
			{
				for (int j = 0; j < customMats.Length; j++)
				{
					if (mat.name.Contains(customMats[j].name[2..]))
						mats.Add(customMats[j]);
				}
			}
			recoveredRendererMaterials.Add(render.GetInstanceID(), mats);
		}

	}
	[HarmonyPostfix]
	[HarmonyPatch(typeof(BuildMachine), nameof(BuildMachine.Preview_SetMaterial))]
	private static void BuildMachine_Preview_SetMaterial(BuildMachine __instance, Transform root)
	{
		int playerId = OnlineHelper.myPlayerID;
		if (NetworkManager.ins != null && NetworkManager.ins.curGameMode != NetworkManager.NetworkGameMode.offline)
			playerId = __instance.MachineRoot.GetComponent<StatusManager>()._sync?.playerID - 1 ?? OnlineHelper.myPlayerID;

		var renders = root.GetComponentsInChildren<Renderer>();
		foreach (var render in renders)
		{
			if (render) continue;
			if (render.TryGetComponent<VisualEffect>(out var vfx)) continue;

			bool IsSub = MyUtility.GetModuleDataInParent(render.transform)._SubPalette;
			recoveredRendererMaterials.TryGetValue(render.GetInstanceID(), out var premadeArray);
			ReassignMaterials(render, IsSub, playerId, premadeArray);
		}
		recoveredRendererMaterials.Clear();
	}
}