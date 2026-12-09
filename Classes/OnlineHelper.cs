using System.Text.Json;
using HarmonyLib;
using ArchEmperorLib;

namespace ArchExpansionMod;

public class OnlineHelper
{
	public static int myPlayerID = 0; // +1 in NetworkSync
	public static void RPC_SendString(string command, string data)
	{
		RPCComms.RPC_SendString(MyPluginInfo.PLUGIN_GUID, command, data);
	}

	public static void RPC_SetCustomData(string data)
	{
		var args = data.Split("::");
		if (args.Length <= 0 || args.Length > 2) return;

		bool ok = int.TryParse(args[0], out int playerId);
		if (ok)
			ModMachineBuild.SetCustomData(playerId, args[1]);
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(NetworkSync._Init_AfterSpawn_d__116), nameof(NetworkSync._Init_AfterSpawn_d__116.MoveNext))]
	private static void StatusManager_SetSync(NetworkSync._Init_AfterSpawn_d__116 __instance, ref bool __result)
	{
		if (__result == false)
		{
			if (!__instance.__4__this.myStatus.IsMyPlayer) return;
			myPlayerID = __instance.__4__this.playerID - 1;
			Plugin.LogInfo("Player ID assigned: " + myPlayerID);
			ModMachineBuild.customMachineDatas[myPlayerID] = ModMachineBuild.myCustomData;
		}
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(NetworkManager), nameof(NetworkManager.OnDisconnectedFromServer))]
	[HarmonyPatch(typeof(NetworkManager._ForceDisconnectRoutine_d__61), nameof(NetworkManager._ForceDisconnectRoutine_d__61.MoveNext))]
	[HarmonyPatch(typeof(MatchmakingUI), nameof(MatchmakingUI.DisconnectInCoopSession))]
	[HarmonyPatch(typeof(MatchmakingUI), nameof(MatchmakingUI.DisconnectInLooby))]
	[HarmonyPatch(typeof(MatchmakingUI), nameof(MatchmakingUI.DisconnectInSession))]
	private static void OnConnectionExit()
	{
		myPlayerID = 0;
		ModMachineBuild.customMachineDatas[myPlayerID] = ModMachineBuild.myCustomData;
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(NetworkBridge), nameof(NetworkBridge.SendBuildData))]
	private static void NetworkBridge_SendBuildData(int id, int receiverId)
	{
		if (receiverId == -1)
		{
			var data = ModMachineBuild.ConstructNetworkData(ModMachineBuild.myCustomData);
			string json = JsonSerializer.Serialize(data, Plugin.jsonInlineOptions);
			RPC_SendString("SetCustomData", $"{id}::{json}");
		}
	}

}