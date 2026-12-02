using System;
using UnityEngine;

namespace ArchExpansionMod
{
	public static class Utils
	{
		public static Color ParseString2Color(string value)
		{
			string[] arr = value.Split(':');
			try
			{
				return new Color(float.Parse(arr[0]), float.Parse(arr[1]), float.Parse(arr[2]));
			}
			catch (Exception)
			{
				return Color.black;
			}
		}
		public static string ParseColor2String(Color value)
		{
			string val = $"{Math.Round(value.r, 4)}:{Math.Round(value.g, 4)}:{Math.Round(value.b, 4)}";
			val = val.Replace('.', ',');
			return val;
		}
	}
}