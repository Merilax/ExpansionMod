using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using HarmonyLib;
using UnityEngine;
using UnityEngine.VFX;
using UniverseLib;

namespace ArchExpansionMod;

public class ModMachineBuildManager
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
				mainMaterials[i] = new(Plugin.assets.LoadAsset<Material>(matNames[i]));
				subMaterials[i] = new(Plugin.assets.LoadAsset<Material>(matNames[i + 4]));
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
	// public static Material[] mainMaterials = [null, null, null, null];
	// public static Material[] subMaterials = [null, null, null, null];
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

	private static CustomMachineData ConstructDataFromNetwork(CustomMachineDataNetwork netData)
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
	private static CustomMachineDataNetwork ConstructNetworkData(CustomMachineData data)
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

	private static void CopyMatData(MaterialData source, MaterialData target)
	{
		target._color = source._color;
		target._metallic = source._metallic;
		target._pearl = source._pearl;
		target._mat = source._mat;
		target._dirt = source._dirt;
		target._rust = source._rust;
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(BuildMachine._ExecuteBuildMachine_Q_d__47), nameof(BuildMachine._ExecuteBuildMachine_Q_d__47.MoveNext))]
	private static void OnExecuteBuildMachine_Pre1(BuildMachine._ExecuteBuildMachine_Q_d__47 __instance)
	{
		if (__instance.__1__state != 0) return;
		OnLoadMachine(__instance.__4__this.FileName, __instance.__4__this);
	}
	[HarmonyPrefix]
	[HarmonyPatch(typeof(BuildMachine._ExecuteBuildMachine_Q_d__48), nameof(BuildMachine._ExecuteBuildMachine_Q_d__48.MoveNext))]
	private static void OnExecuteBuildMachine_Pre2(BuildMachine._ExecuteBuildMachine_Q_d__48 __instance)
	{
		if (__instance.__1__state != 0) return;
		OnLoadMachine(__instance.__4__this.FileName, __instance.__4__this);
	}

	private static void OnLoadMachine(string FileName, BuildMachine build = null)
	{
		Plugin.LogInfo(FileName);
		if (!FileName.StartsWith("Machine")) return;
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
	[HarmonyPatch(typeof(NetworkBridge), nameof(NetworkBridge.SendBuildData))]
	private static void NetworkBridge_SendBuildData(int id, int receiverId)
	{
		if (receiverId == -1)
		{
			var data = ConstructNetworkData(myCustomData);
			string json = JsonSerializer.Serialize(data, Plugin.jsonInlineOptions);
			OnlineHelper.RPC_SendString("SetCustomData", $"{id}::{json}");
		}
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(BuildMachine), nameof(BuildMachine.RefreshMats))]
	private static void BuildMachine_RefreshMats(BuildMachine __instance, bool IsMain)
	{
		int playerId;
		if (NetworkManager.ins.curGameMode == NetworkManager.NetworkGameMode.offline) playerId = OnlineHelper.myPlayerID;
		else playerId = __instance.MachineRoot.GetComponent<StatusManager>()._sync?.playerID - 1 ?? OnlineHelper.myPlayerID;

		List<MaterialData> materialDatas = IsMain ? customMachineDatas[playerId].mainMatData : customMachineDatas[playerId].subMatData;
		Material[] materials = IsMain ? customMachineDatas[playerId].mainMaterials : customMachineDatas[playerId].subMaterials;
		for (int i = 0; i < 4; i++)
		{
			__instance.RefreshCompositeMechShader(materials[i], materialDatas[i], materialDatas[i]._color);
		}

		if (playerId == OnlineHelper.myPlayerID || playerId == -1) myCustomData = customMachineDatas[playerId];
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
		if (currentEditMaterialIndex < 0) return;
		int playerId = OnlineHelper.myPlayerID;
		List<MaterialData> materialDatas = __instance.MDM.CurrentPaletteIsMain ? customMachineDatas[playerId].mainMatData : customMachineDatas[playerId].subMatData;

		CopyMatData(md, materialDatas[currentEditMaterialIndex]);

		if (playerId == OnlineHelper.myPlayerID || playerId == -1) myCustomData = customMachineDatas[playerId];
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(BuildMachine), nameof(BuildMachine.RefreshCompositeMechShader))]
	private static void BuildMachine_RefreshCompositeMechShader(Material m, MaterialData md, ref bool __runOriginal)
	{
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
	private static void SetPalette(BuildMachine __instance, Renderer Ren, bool IsSub)
	{
		if (Ren == null) return;
		if (Ren.TryGetComponent<VisualEffect>(out var vfx)) return;

		int playerId;
		if (NetworkManager.ins.curGameMode == NetworkManager.NetworkGameMode.offline) playerId = OnlineHelper.myPlayerID;
		else playerId = __instance.MachineRoot.GetComponent<StatusManager>()._sync?.playerID - 1 ?? OnlineHelper.myPlayerID;

		ReassignMaterials(Ren, IsSub, playerId);
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(BuildMachine), nameof(BuildMachine.Preview_InitMaterial))]
	private static void Preview_InitMaterial(BuildMachine __instance)
	{
		int playerId;
		if (NetworkManager.ins.curGameMode == NetworkManager.NetworkGameMode.offline) playerId = OnlineHelper.myPlayerID;
		else playerId = __instance.MachineRoot.GetComponent<StatusManager>()._sync?.playerID - 1 ?? OnlineHelper.myPlayerID;

		List<MaterialData> materialDatas = customMachineDatas[playerId].mainMatData;
		Material[] materials = customMachineDatas[playerId].mainMaterials;
		for (int i = 0; i < 4; i++)
			__instance.RefreshCompositeMechShader(materials[i], materialDatas[i], materialDatas[i]._color);
		materialDatas = customMachineDatas[playerId].subMatData;
		materials = customMachineDatas[playerId].subMaterials;
		for (int i = 0; i < 4; i++)
			__instance.RefreshCompositeMechShader(materials[i], materialDatas[i], materialDatas[i]._color);

		if (playerId == OnlineHelper.myPlayerID || playerId == -1) myCustomData = customMachineDatas[playerId];
	}

	private static Dictionary<int, Il2CppSystem.Collections.Generic.List<Material>> recoveredRendererMaterials = [];
	[HarmonyPrefix]
	[HarmonyPatch(typeof(BuildMachine), nameof(BuildMachine.Preview_SetMaterial))] // WARN: IsSecret is not accounted for.
	private static void Preview_SetMaterial_Pre(BuildMachine __instance, Transform root)
	{
		recoveredRendererMaterials.Clear();
		
		int playerId;
		if (NetworkManager.ins.curGameMode == NetworkManager.NetworkGameMode.offline) playerId = OnlineHelper.myPlayerID;
		else playerId = __instance.MachineRoot.GetComponent<StatusManager>()._sync?.playerID - 1 ?? OnlineHelper.myPlayerID;

		var renders = root.GetComponentsInChildren<Renderer>();
		foreach (var render in renders)
		{
			if (render.GetActualType() == typeof(VFXRenderer)) continue;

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
	private static void Preview_SetMaterial(BuildMachine __instance, Transform root)
	{
		int playerId;
		if (NetworkManager.ins.curGameMode == NetworkManager.NetworkGameMode.offline) playerId = OnlineHelper.myPlayerID;
		else playerId = __instance.MachineRoot.GetComponent<StatusManager>()._sync?.playerID - 1 ?? OnlineHelper.myPlayerID;

		var renders = root.GetComponentsInChildren<Renderer>();
		foreach (var render in renders)
		{
			if (render.GetActualType() == typeof(VFXRenderer)) continue;
			bool IsSub = MyUtility.GetModuleDataInParent(render.transform)._SubPalette;
			recoveredRendererMaterials.TryGetValue(render.GetInstanceID(), out var premadeArray);
			ReassignMaterials(render, IsSub, playerId, premadeArray);
		}
		recoveredRendererMaterials.Clear();
	}
}

public class ColorConverter : JsonConverter<Color>
{
	public override Color Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		string val = reader.GetString();
		string[] arr = val.Split(':');
		try
		{
			return new Color(float.Parse(arr[0]), float.Parse(arr[1]), float.Parse(arr[2]));
		}
		catch (Exception)
		{
			return Color.black;
		}
	}

	public override void Write(Utf8JsonWriter writer, Color value, JsonSerializerOptions options)
	{
		string val = $"{Math.Round(value.r, 4)}:{Math.Round(value.g, 4)}:{Math.Round(value.b, 4)}";
		writer.WriteStringValue(val);
	}
}

public class MaterialDataConverter : JsonConverter<MaterialData>
{
	private struct MaterialDataCopy
	{
		public Color _color;
		public float _mat, _metallic, _pearl;
		public float[] _dirt, _rust;

	}
	public override MaterialData Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		MaterialDataCopy wrapper = JsonSerializer.Deserialize<MaterialDataCopy>(reader.GetString(), Plugin.jsonIndentedOptions);
		try
		{
			return new MaterialData()
			{
				_color = wrapper._color,
				_mat = wrapper._mat,
				_metallic = wrapper._metallic,
				_pearl = wrapper._pearl,
				_dirt = wrapper._dirt,
				_rust = wrapper._rust,
			};
		}
		catch (Exception)
		{
			return new MaterialData();
		}
	}

	public override void Write(Utf8JsonWriter writer, MaterialData value, JsonSerializerOptions options)
	{
		MaterialDataCopy wrapper = new()
		{
			_color = value._color,
			_mat = value._mat,
			_metallic = value._metallic,
			_pearl = value._pearl,
			_dirt = value._dirt,
			_rust = value._rust,
		};
		string json = JsonSerializer.Serialize(wrapper, Plugin.jsonIndentedOptions);
		writer.WriteStringValue(json);
	}
}