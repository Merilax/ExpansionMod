using System;
using System.Text.Json;
using System.Text.Json.Serialization;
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
}