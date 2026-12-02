using HarmonyLib;

namespace ArchExpansionMod;

public class OnlineHelper
{
	public static int myPlayerID = 0; // +1 in NetworkSync
	public static void RPC_SendString(string command, string data)
	{
		Plugin.LogInfo($"Sending ArchEmperor RPC command: {command}");
		Plugin.LogDebug(data);
		NetworkManager.ins.networkBridge?.RPC_SendInformation(0, "@rchRPC", command, data);
	}

	[HarmonyPrefix]
	[HarmonyPatch(typeof(UI_InGame), nameof(UI_InGame.SetInfomationNetwork))]
	private static void RPC_Receiver(string targetName, string subjectName, string helperName, ref bool __runOriginal)
	{
		if (!targetName.StartsWith("@rchRPC")) return;
		__runOriginal = false;

		Plugin.LogInfo($"Received ArchEmperor RPC command: {subjectName}");
		Plugin.LogDebug(helperName);

		if (subjectName == "SetCustomData")
		{
			var args = helperName.Split("::");
			if (args.Length <= 0 || args.Length > 2) return;

			bool ok = int.TryParse(args[0], out int playerId);
			if (ok)
				ModMachineBuildManager.SetCustomData(playerId, args[1]);
		}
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
			ModMachineBuildManager.customMachineDatas[myPlayerID] = ModMachineBuildManager.myCustomData;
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
		ModMachineBuildManager.customMachineDatas[myPlayerID] = ModMachineBuildManager.myCustomData;
	}
}