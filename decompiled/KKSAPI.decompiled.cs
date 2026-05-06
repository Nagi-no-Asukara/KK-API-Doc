using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security;
using System.Security.Permissions;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Xml;
using ADV;
using ActionGame;
using ActionGame.Chara;
using ActionGame.Communication;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using ChaCustom;
using Cysharp.Threading.Tasks;
using Cysharp.Threading.Tasks.CompilerServices;
using ExtensibleSaveFormat;
using H;
using HarmonyLib;
using Illusion.Component;
using Illusion.Extensions;
using Illusion.Game;
using IllusionUtility.GetUtility;
using IllusionUtility.SetUtility;
using JetBrains.Annotations;
using KKAPI;
using KKAPI.Chara;
using KKAPI.MainGame;
using KKAPI.Maker;
using KKAPI.Maker.UI;
using KKAPI.Maker.UI.Sidebar;
using KKAPI.Studio;
using KKAPI.Studio.SaveLoad;
using KKAPI.Studio.UI;
using KKAPI.Studio.UI.Toolbars;
using KKAPI.Utilities;
using Manager;
using MessagePack;
using Microsoft.CodeAnalysis;
using Mono.Cecil;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using MonoMod.Utils;
using PAP.Assist;
using SaveData;
using SceneAssist;
using Sound;
using Studio;
using TMPro;
using UniRx;
using UniRx.Triggers;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using XUnity.AutoTranslator.Plugin.Core;

[assembly: CompilationRelaxations(8)]
[assembly: RuntimeCompatibility(WrapNonExceptionThrows = true)]
[assembly: Debuggable(DebuggableAttribute.DebuggingModes.IgnoreSymbolStoreSequencePoints)]
[assembly: AssemblyTitle("KKSAPI")]
[assembly: AssemblyDescription("Modding API for Koikatsu Sunshine")]
[assembly: AssemblyCompany("ManlyMarco")]
[assembly: AssemblyProduct("KKSAPI")]
[assembly: AssemblyCopyright("Copyright ©  2021")]
[assembly: ComVisible(false)]
[assembly: Guid("74c2db86-55bb-47b4-9805-51b5b992ef35")]
[assembly: AssemblyFileVersion("1.46.1")]
[assembly: TargetFramework(".NETFramework,Version=v4.6", FrameworkDisplayName = ".NET Framework 4.6")]
[assembly: SecurityPermission(SecurityAction.RequestMinimum, SkipVerification = true)]
[assembly: AssemblyVersion("1.46.1.0")]
[module: UnverifiableCode]
namespace Microsoft.CodeAnalysis
{
	[CompilerGenerated]
	[Embedded]
	internal sealed class EmbeddedAttribute : Attribute
	{
	}
}
namespace System.Runtime.CompilerServices
{
	[CompilerGenerated]
	[Embedded]
	internal sealed class IsReadOnlyAttribute : Attribute
	{
	}
}
namespace KoiSkinOverlayX
{
	/// <summary>
	/// A class for storing textures that should be saved and loaded from extended data's <see cref="T:ExtensibleSaveFormat.PluginData" /> (e.g. to character cards and scenes).
	/// Duplicate textures are automatically handled so that only one copy of the texture is held in memory and saved.
	/// </summary>
	public class TextureStorage : IDisposable
	{
		private sealed class TextureHolder : IDisposable
		{
			private readonly TextureFormat _format;

			private byte[] _data;

			private Texture2D _texture;

			public byte[] Data
			{
				get
				{
					return _data;
				}
				set
				{
					Dispose();
					_data = value;
				}
			}

			public Texture2D Texture
			{
				get
				{
					//IL_001e: Unknown result type (might be due to invalid IL or missing references)
					if ((Object)(object)_texture == (Object)null && _data != null)
					{
						_texture = _data.LoadTexture(_format);
					}
					return _texture;
				}
			}

			public TextureHolder(byte[] data, TextureFormat format)
			{
				//IL_001d: Unknown result type (might be due to invalid IL or missing references)
				//IL_001e: Unknown result type (might be due to invalid IL or missing references)
				Data = data ?? throw new ArgumentNullException("data");
				_format = format;
			}

			public void Dispose()
			{
				if ((Object)(object)_texture != (Object)null)
				{
					Object.Destroy((Object)(object)_texture);
					_texture = null;
				}
			}
		}

		private const string DataMarker = "_TextureID_";

		private readonly Dictionary<int, TextureHolder> _data = new Dictionary<int, TextureHolder>();

		private readonly TextureFormat _format;

		/// <summary>
		/// Create a new TextureStorage.
		/// </summary>
		/// <param name="format">Format of the loaded textures. It doesn't affect data saved to extended data.</param>
		public TextureStorage(TextureFormat format = (TextureFormat)5)
		{
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			_format = format;
		}

		void IDisposable.Dispose()
		{
			lock (_data)
			{
				foreach (KeyValuePair<int, TextureHolder> datum in _data)
				{
					datum.Value?.Dispose();
				}
				_data.Clear();
			}
		}

		/// <summary>
		/// Remove unused textures based on a list of used IDs. Textures with IDs not in the list will be removed.
		/// </summary>
		/// <param name="usedIDs">A list of IDs to be kept if they exist</param>
		public void PurgeUnused(IEnumerable<int> usedIDs)
		{
			if (usedIDs == null)
			{
				throw new ArgumentNullException("usedIDs");
			}
			HashSet<int> hashSet = new HashSet<int>(usedIDs);
			lock (_data)
			{
				foreach (KeyValuePair<int, TextureHolder> item in _data.ToList())
				{
					bool flag = hashSet.Contains(item.Key);
					if (!flag || item.Value?.Data == null)
					{
						Console.WriteLine(string.Format("Removing {0} texture with ID {1}", flag ? "empty" : "unused", item.Key));
						item.Value?.Dispose();
						_data.Remove(item.Key);
					}
				}
			}
		}

		/// <summary>
		/// Get IDs of all textures stored in this object.
		/// </summary>
		public int[] GetAllTextureIDs()
		{
			lock (_data)
			{
				return _data.Keys.ToArray();
			}
		}

		/// <summary>
		/// Clear the texture list and optionally destroy all textures.
		/// </summary>
		public void Clear(bool destroy = true)
		{
			lock (_data)
			{
				if (destroy)
				{
					((IDisposable)this).Dispose();
				}
				else
				{
					_data.Clear();
				}
			}
		}

		/// <summary>
		/// Load textures from extended data that were stored with <see cref="M:KoiSkinOverlayX.TextureStorage.Save(ExtensibleSaveFormat.PluginData)" />.
		/// </summary>
		public void Load(PluginData data)
		{
			//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
			if (data == null)
			{
				throw new ArgumentNullException("data");
			}
			lock (_data)
			{
				foreach (KeyValuePair<string, object> item in data.data.Where((KeyValuePair<string, object> x) => x.Key.StartsWith("_TextureID_")))
				{
					string text = item.Key.Substring("_TextureID_".Length);
					if (!int.TryParse(text, out var result))
					{
						KoikatuAPI.Logger.LogDebug((object)("Invalid ID " + text + " in key " + item.Key));
						continue;
					}
					byte[] array = item.Value as byte[];
					if (array == null && item.Value != null)
					{
						KoikatuAPI.Logger.LogDebug((object)$"Invalid value of ID {result}. Should be of type byte[] but is {item.Value.GetType()}");
					}
					else
					{
						_data[result] = new TextureHolder(array, _format);
					}
				}
			}
		}

		/// <summary>
		/// Save textures stored in this object to extended data. Can be loaded later with <see cref="M:KoiSkinOverlayX.TextureStorage.Load(ExtensibleSaveFormat.PluginData)" />.
		/// </summary>
		public void Save(PluginData data)
		{
			if (data == null)
			{
				throw new ArgumentNullException("data");
			}
			lock (_data)
			{
				foreach (KeyValuePair<int, TextureHolder> datum in _data)
				{
					if (datum.Value != null)
					{
						data.data["_TextureID_" + datum.Key] = datum.Value.Data;
					}
				}
			}
		}

		/// <summary>
		/// Store a texture and get an ID representing it. The ID can be used to get the texture with <see cref="M:KoiSkinOverlayX.TextureStorage.GetSharedTexture(System.Int32)" />.
		/// If you try to store a texture that was already stored before, the ID of the previous texture is returned so there are no multiple identical textures stored.
		/// </summary>
		/// <param name="tex">Raw PNG data of the texture. If you reuse a texture make sure you always use the same PNG data or deduplicating won't work.</param>
		public int StoreTexture(byte[] tex)
		{
			//IL_0096: Unknown result type (might be due to invalid IL or missing references)
			if (tex == null)
			{
				throw new ArgumentNullException("tex");
			}
			lock (_data)
			{
				KeyValuePair<int, TextureHolder> keyValuePair = _data.FirstOrDefault((KeyValuePair<int, TextureHolder> x) => x.Value != null && x.Value.Data.SequenceEqualFast(tex));
				if (keyValuePair.Value != null)
				{
					Console.WriteLine("StoreTexture - Texture already exists, reusing it");
					return keyValuePair.Key;
				}
				int num;
				for (num = Random.Range(1000, 9990); _data.ContainsKey(num); num++)
				{
				}
				_data[num] = new TextureHolder(tex, _format);
				return num;
			}
		}

		/// <summary>
		/// Get a texture based on texture ID. The same texture is returned every time, so it shouldn't be destroyed.
		/// </summary>
		/// <param name="id">ID of the texture you want to get. You get the ID when using <see cref="M:KoiSkinOverlayX.TextureStorage.StoreTexture(System.Byte[])" />.</param>
		/// <returns></returns>
		public Texture2D GetSharedTexture(int id)
		{
			lock (_data)
			{
				if (_data.TryGetValue(id, out var value))
				{
					if (value == null)
					{
						return null;
					}
					if (((Object)(object)value.Texture).IsDestroyed())
					{
						KoikatuAPI.Logger.LogDebug((object)$"Texture ID={id} from TextureStorage was destroyed, recreating");
					}
					return value.Texture;
				}
			}
			KoikatuAPI.Logger.LogWarning((object)("Tried getting texture with nonexisting ID: " + id));
			return null;
		}
	}
}
namespace KKAPI
{
	/// <summary>
	/// Provides overall information about the game and the API itself, and provides some useful tools.
	/// More information is available in project wiki at https://gitgoon.dev/IllusionMods/IllusionModdingAPI/wiki
	/// </summary>
	[BepInPlugin("marco.kkapi", "Modding API", "1.46.1")]
	[BepInDependency(/*Could not decode attribute arguments.*/)]
	[BepInDependency("com.bepis.bepinex.extendedsave", "19.4")]
	[BepInIncompatibility("com.bepis.makerapi")]
	public class KoikatuAPI : BaseUnityPlugin
	{
		private static class GlobalHooks
		{
			public static void Init()
			{
				Harmony.CreateAndPatchAll(typeof(GlobalHooks), (string)null);
			}

			/// <summary>
			/// UniTasks can fail silently if an exception is thrown and it bubbles all the way up to a unity event method that was made async.
			/// This enusres that the exception is logged. Only warning because it might be manually caught or it might not be in an unity event, in both cases not causing a silent crash.
			/// </summary>
			[HarmonyPostfix]
			[HarmonyPatch(typeof(ExceptionHolder), "GetException")]
			private static void LogUnitaskException(ExceptionDispatchInfo __result)
			{
				if (__result != null)
				{
					Debug.LogWarning((object)("Exception has been thrown inside a UniTask, it might crash the task if not caught! (ExceptionHolder.GetException)\n" + __result.SourceException));
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(AsyncUniTaskMethodBuilder), "SetException")]
			private static void LogUnitaskException(Exception exception)
			{
				if (exception != null && !(exception is OperationCanceledException))
				{
					Debug.LogWarning((object)("Exception has been thrown inside a UniTask, it might crash the task if not caught! (AsyncUniTaskMethodBuilder.SetException)\n" + exception));
				}
			}
		}

		internal enum RememberFilePickerFolderSetting
		{
			Enabled = 1,
			ResetOnRestart,
			Disabled
		}

		/// <summary>
		/// The studio process name for use with <see cref="T:BepInEx.BepInProcess" /> attributes.
		/// </summary>
		public const string StudioProcessName = "CharaStudio";

		/// <summary>
		/// The game process name for use with <see cref="T:BepInEx.BepInProcess" /> attributes.
		/// This is for the jp release. In almost all cases should be used together with the steam version.
		/// </summary>
		public const string GameProcessName = "KoikatsuSunshine";

		/// <summary>
		/// The VR module process name for use with <see cref="T:BepInEx.BepInProcess" /> attributes.
		/// This is for the jp release. In almost all cases should be used together with the steam version.
		/// </summary>
		public const string VRProcessName = "KoikatsuSunshine_VR";

		private static readonly bool _isVr = Application.productName == "KoikatsuSunshine_VR";

		/// <summary>
		/// Version of this assembly/plugin.
		/// WARNING: This is a const field, therefore it will be copied to your assembly!
		/// Use this field to check if the installed version of the plugin is up to date by adding this attribute to your plugin class:
		/// <code>[BepInDependency(KoikatuAPI.GUID, KoikatuAPI.VersionConst)]</code>
		/// THIS VALUE WILL NOT BE READ FROM THE INSTALLED VERSION, YOU WILL READ THE VALUE FROM THIS VERSION THAT YOU COMPILE YOUR PLUGIN AGAINST!
		/// More info: https://stackoverflow.com/questions/55984/what-is-the-difference-between-const-and-readonly
		/// </summary>
		public const string VersionConst = "1.46.1";

		/// <summary>
		/// GUID of this plugin, use for checking dependancies with <see cref="T:BepInEx.BepInDependency" />."/&gt;
		/// </summary>
		public const string GUID = "marco.kkapi";

		/// <summary>
		/// Enables display of additional log messages when certain events are triggered within KKAPI. 
		/// Useful for plugin devs to understand when controller messages are fired.
		/// </summary>
		[Browsable(false)]
		public static bool EnableDebugLogging
		{
			get
			{
				return EnableDebugLoggingSetting.Value;
			}
			set
			{
				EnableDebugLoggingSetting.Value = value;
			}
		}

		private static ConfigEntry<bool> EnableDebugLoggingSetting { get; set; }

		internal static ConfigEntry<RememberFilePickerFolderSetting> RememberFilePickerFolder { get; set; }

		internal static KoikatuAPI Instance { get; private set; }

		internal static ManualLogSource Logger { get; private set; }

		/// <summary>
		/// Can be used to detect if application is currently quitting.
		/// </summary>
		/// <value>
		///   <c>true</c> if application is quitting; otherwise, <c>false</c>.
		/// </value>
		public static bool IsQuitting { get; internal set; }

		/// <summary>
		/// Occurs when application is quitting.
		/// Plugins can use this to do things like write config files and caches, or stop outstanding coroutines to prevent shutdown delays.
		/// Note: This event might not fire if the game isn't closed cleanly (hard crashes, killed process, closing the console window, etc.).
		/// </summary>
		public static event EventHandler Quitting;

		private void Awake()
		{
			BaseAwake();
			bool insideStudio = Application.productName == "CharaStudio";
			MakerAPI.Init(insideStudio);
			StudioAPI.Init(insideStudio);
			CharacterApi.Init();
			GameAPI.Init(insideStudio);
			GlobalHooks.Init();
		}

		private void Start()
		{
			AccessoriesApi.Init();
		}

		/// <summary>
		/// Get current game mode. 
		/// </summary>
		public static GameMode GetCurrentGameMode()
		{
			if (StudioAPI.InsideStudio)
			{
				return GameMode.Studio;
			}
			if (MakerAPI.InsideMaker)
			{
				return GameMode.Maker;
			}
			if (SingletonInitializer<Game>.initialized)
			{
				return GameMode.MainGame;
			}
			return GameMode.Unknown;
		}

		/// <summary>
		/// Get current version of the game.
		/// </summary>
		public static Version GetGameVersion()
		{
			return GameSystem.GameVersion;
		}

		/// <summary>
		/// Check if the game is the Steam release instead of the original Japanese release.
		/// <remarks>It's best to not rely on this and instead make the same code work in both versions (if possible).</remarks>
		/// </summary>
		[Obsolete("Not implemented yet, always false")]
		public static bool IsSteamRelease()
		{
			return false;
		}

		/// <summary>
		/// Check if this is the official VR module. Main game VR mods are ignored (returns false).
		/// </summary>
		public static bool IsVR()
		{
			return _isVr;
		}

		/// <summary>
		/// Needs to be called at the start of Awake
		/// </summary>
		private void BaseAwake()
		{
			//IL_026c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0271: Unknown result type (might be due to invalid IL or missing references)
			//IL_0296: Unknown result type (might be due to invalid IL or missing references)
			//IL_02c0: Expected O, but got Unknown
			Instance = this;
			Logger = ((BaseUnityPlugin)this).Logger;
			EnableDebugLoggingSetting = ((BaseUnityPlugin)this).Config.Bind<bool>("Debug", "Show debug messages", false, "Enables display of additional log messages when certain events are triggered within KKAPI. Useful for plugin devs to understand when controller messages are fired. Changes take effect after game restart.");
			RememberFilePickerFolder = ((BaseUnityPlugin)this).Config.Bind<RememberFilePickerFolderSetting>("General", "Remember last folder in file pickers", RememberFilePickerFolderSetting.Enabled, "If enabled, file picker dialogs will remember the last opened folder and open inside of it instead of the default folder. If disabled, the dialogs will always open in the default folder.\n\n'Reset On Restart' will remember the last opened folders only until the game is restarted, after which they will be reset.\n\nWarning: This setting only applies to plugins that use the file picker through this API.");
			Logger.LogDebug((object)$"Game version {GetGameVersion()} running under {Thread.CurrentThread.CurrentCulture.Name} culture at UTC time {DateTime.UtcNow:yyyy/MM/dd HH:mm:ss}");
			string path = Path.Combine(Paths.GameRootPath, "abdata");
			if (Directory.Exists(path))
			{
				string[] files = Directory.GetFiles(path, "add*", SearchOption.TopDirectoryOnly);
				if (files.Any())
				{
					string[] value = (from x in files.Select(Path.GetFileName)
						where x != null && x.Length > 3
						select x.Substring(3)).OrderBy((string x) => x, new WindowsStringComparer()).ToArray();
					Logger.LogDebug((object)("Installed DLC: " + string.Join(" ", value)));
				}
			}
			Logger.LogDebug((object)string.Format("Processor: {0} ({1} threads @ {2}MHz); RAM: {3}MB ({4}% used); OS: {5}", SystemInfo.processorType, SystemInfo.processorCount, SystemInfo.processorFrequency, SystemInfo.systemMemorySize, MemoryInfo.GetCurrentStatus()?.dwMemoryLoad.ToString() ?? "--", SystemInfo.operatingSystem));
			PrintFileIfExists(".doorstop_version");
			PrintFileIfExists("version");
			SceneManager.sceneLoaded += delegate(Scene scene, LoadSceneMode mode)
			{
				//IL_0011: Unknown result type (might be due to invalid IL or missing references)
				Logger.LogDebug((object)$"SceneManager.sceneLoaded - {((Scene)(ref scene)).name} in {mode} mode");
			};
			SceneManager.sceneUnloaded += delegate(Scene scene)
			{
				Logger.LogDebug((object)("SceneManager.sceneUnloaded - " + ((Scene)(ref scene)).name));
			};
			SceneManager.activeSceneChanged += delegate(Scene prev, Scene next)
			{
				Logger.LogDebug((object)("SceneManager.activeSceneChanged - from " + ((Scene)(ref prev)).name + " to " + ((Scene)(ref next)).name));
			};
			if (!TomlTypeConverter.CanConvert(typeof(Rect)))
			{
				TomlTypeConverter.AddConverter(typeof(Rect), new TypeConverter
				{
					ConvertToObject = delegate(string s, Type type)
					{
						//IL_0002: Unknown result type (might be due to invalid IL or missing references)
						//IL_0121: Unknown result type (might be due to invalid IL or missing references)
						Rect val = default(Rect);
						if (s != null)
						{
							string text = s.Trim('{', '}').Replace(" ", "");
							string[] array = text.Split(',');
							foreach (string text2 in array)
							{
								string[] array2 = text2.Split(':');
								if (array2.Length == 2 && float.TryParse(array2[1], out var result))
								{
									switch (array2[0].Trim('"'))
									{
									case "x":
										((Rect)(ref val)).x = result;
										break;
									case "y":
										((Rect)(ref val)).y = result;
										break;
									case "width":
									case "z":
										((Rect)(ref val)).width = result;
										break;
									case "height":
									case "w":
										((Rect)(ref val)).height = result;
										break;
									}
								}
							}
						}
						return val;
					},
					ConvertToString = delegate(object o, Type type)
					{
						//IL_0001: Unknown result type (might be due to invalid IL or missing references)
						//IL_0006: Unknown result type (might be due to invalid IL or missing references)
						Rect val = (Rect)o;
						return string.Format(CultureInfo.InvariantCulture, "{{ \"x\":{0}, \"y\":{1}, \"width\":{2}, \"height\":{3} }}", ((Rect)(ref val)).x, ((Rect)(ref val)).y, ((Rect)(ref val)).width, ((Rect)(ref val)).height);
					}
				});
			}
			OpenFileDialog.LoadFilePickerStates();
			Application.quitting += delegate
			{
				OnQuitting(EventArgs.Empty);
			};
			static void PrintFileIfExists(string fileName)
			{
				string path2 = Path.Combine(Paths.GameRootPath, fileName);
				if (File.Exists(path2))
				{
					string text = File.ReadAllText(path2).Trim();
					if (!string.IsNullOrEmpty(text))
					{
						Logger.LogDebug((object)("Contents of the '" + fileName + "' file: " + text));
					}
				}
			}
		}

		private void OnGUI()
		{
			GlobalTooltips.OnGUI();
			TextureSaveHandlerBase.DoOnGUI();
			GlobalContextMenu.OnGUI();
		}

		private void Update()
		{
			GlobalTooltips.Update();
		}

		/// <summary>
		/// Check if a plugin is loaded and has at least the minimum version. 
		/// If the plugin is missing or older than minimumVersion, user is shown an error message on screen and false is returned.
		/// Warning: Run only from Start, not from constructor or Awake because some plugins might not be loaded yet!
		/// </summary>
		/// <param name="origin">Your plugin</param>
		/// <param name="guid">Guid of the plugin your plugin is dependant on</param>
		/// <param name="minimumVersion">Minimum version of the required plugin</param>
		/// <param name="level">Level of the issue - <code>Error</code> if plugin can't work, <code>Warning</code> if there might be issues, or <code>None</code> to not show any message.</param>
		/// <returns>True if plugin exists and it's version equals or is newer than minimumVersion, otherwise false</returns>
		[Obsolete("Use the new overload of BepInDependency attribute with version number")]
		public unsafe static bool CheckRequiredPlugin(BaseUnityPlugin origin, string guid, Version minimumVersion, LogLevel level = (LogLevel)2)
		{
			//IL_005c: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
			BepInPlugin val = Chainloader.Plugins.Where((BaseUnityPlugin x) => (Object)(object)x != (Object)null).Select((Func<BaseUnityPlugin, BepInPlugin>)MetadataHelper.GetMetadata).FirstOrDefault((BepInPlugin x) => x.GUID == guid);
			if (val == null)
			{
				if ((int)level != 0)
				{
					Logger.LogMessage((object)(((object)(*(LogLevel*)(&level))/*cast due to .constrained prefix*/).ToString().ToUpper() + ": Plugin \"" + guid + "\" required by \"" + MetadataHelper.GetMetadata((object)origin).GUID + "\" was not found!"));
				}
				return false;
			}
			if (minimumVersion > val.Version)
			{
				if ((int)level != 0)
				{
					Logger.LogMessage((object)$"{((object)(*(LogLevel*)(&level))/*cast due to .constrained prefix*/).ToString().ToUpper()}: Plugin \"{guid}\" required by \"{MetadataHelper.GetMetadata((object)origin).GUID}\" is outdated! At least v{minimumVersion} is needed!");
				}
				return false;
			}
			return true;
		}

		/// <summary>
		/// Check if a plugin that is not compatible with your plugin is loaded. 
		/// If the plugin is loaded, user is shown a warning message on screen and true is returned.
		/// Warning: Run only from Start, not from constructor or Awake because some plugins might not be loaded yet!
		/// </summary>
		/// <param name="origin">Your plugin</param>
		/// <param name="guid">Guid of the plugin your plugin is incompatible with</param>
		/// <param name="level">Level of the issue - <code>Error</code> if plugin can't work, <code>Warning</code> if there might be issues, or <code>None</code> to not show any message.</param>
		/// <returns>True if plugin exists, otherwise false</returns>
		[Obsolete("Use the new attribute BepInIncompatibility")]
		public unsafe static bool CheckIncompatiblePlugin(BaseUnityPlugin origin, string guid, LogLevel level = (LogLevel)4)
		{
			//IL_005c: Unknown result type (might be due to invalid IL or missing references)
			BepInPlugin val = Chainloader.Plugins.Where((BaseUnityPlugin x) => (Object)(object)x != (Object)null).Select((Func<BaseUnityPlugin, BepInPlugin>)MetadataHelper.GetMetadata).FirstOrDefault((BepInPlugin x) => x.GUID == guid);
			if (val != null)
			{
				if ((int)level != 0)
				{
					Logger.LogMessage((object)(((object)(*(LogLevel*)(&level))/*cast due to .constrained prefix*/).ToString().ToUpper() + ": Plugin \"" + guid + "\" is incompatible with \"" + MetadataHelper.GetMetadata((object)origin).GUID + "\"!"));
				}
				return true;
			}
			return false;
		}

		/// <summary>
		/// Invoke the Action on the main unity thread. Use to synchronize your threads.
		/// </summary>
		[Obsolete("Use ThreadingHelper.Instance.StartSyncInvoke instead")]
		public static void SynchronizedInvoke(Action action)
		{
			ThreadingHelper.Instance.StartSyncInvoke(action);
		}

		internal static void Assert(bool success, string error)
		{
			if (!success)
			{
				Logger.LogWarning((object)("Assertion failed: " + error + "\nat: " + new StackTrace(1)));
			}
		}

		internal void OnQuitting(EventArgs e)
		{
			Logger.LogDebug((object)"The game is quitting!");
			IsQuitting = true;
			KoikatuAPI.Quitting?.Invoke(this, e);
		}
	}
	[BepInPlugin("marco.authordata", "Card Author Data", "1.46.1")]
	[BepInDependency(/*Could not decode attribute arguments.*/)]
	[Browsable(false)]
	[UsedImplicitly]
	internal class CardAuthorData : BaseUnityPlugin
	{
		private sealed class CardAuthorDataController : CharaCustomFunctionController
		{
			private const string AuthorsKey = "Authors";

			private string[] _previousAuthors;

			public IEnumerable<string> Authors
			{
				get
				{
					IEnumerable<string> previousAuthors = _previousAuthors;
					return previousAuthors ?? Enumerable.Empty<string>();
				}
			}

			protected override void OnCardBeingSaved(GameMode currentGameMode)
			{
				//IL_0039: Unknown result type (might be due to invalid IL or missing references)
				//IL_003e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0045: Unknown result type (might be due to invalid IL or missing references)
				//IL_0065: Expected O, but got Unknown
				List<string> list = Authors.ToList();
				if (MakerAPI.InsideMaker && list.LastOrDefault() != CurrentNickname)
				{
					list.Add(CurrentNickname);
				}
				if (list.Any())
				{
					SetExtendedData(new PluginData
					{
						version = 1,
						data = { 
						{
							"Authors",
							(object)LZ4MessagePackSerializer.Serialize<string[]>(list.ToArray())
						} }
					});
				}
				else
				{
					SetExtendedData(null);
				}
			}

			protected override void OnReload(GameMode currentGameMode)
			{
				CharacterLoadFlags characterLoadFlags = MakerAPI.GetCharacterLoadFlags();
				if (ReplacedParts(characterLoadFlags) > 3)
				{
					_previousAuthors = ((characterLoadFlags == null) ? null : new string[1] { "[Unknown]" });
				}
				PluginData extendedData = GetExtendedData();
				if (extendedData != null && extendedData.data.TryGetValue("Authors", out var value) && value is byte[] array)
				{
					_previousAuthors = LZ4MessagePackSerializer.Deserialize<string[]>(array);
				}
			}
		}

		[UsedImplicitly]
		private sealed class CardAuthorDataWindow : ImguiWindow<CardAuthorDataWindow>
		{
			private readonly StringBuilder _sb = new StringBuilder();

			private CardAuthorDataController _controller;

			private Vector2 _scrollPos;

			public static void ToggleShowWindow()
			{
				if (MakerAPI.InsideAndLoaded)
				{
					GameObject gameObject = ((Component)MakerAPI.GetMakerBase()).gameObject;
					CardAuthorDataWindow cardAuthorDataWindow = gameObject.GetComponent<CardAuthorDataWindow>();
					if (!Object.op_Implicit((Object)(object)cardAuthorDataWindow))
					{
						cardAuthorDataWindow = gameObject.AddComponent<CardAuthorDataWindow>();
					}
					((Behaviour)cardAuthorDataWindow).enabled = !((Behaviour)cardAuthorDataWindow).enabled;
				}
			}

			private void Awake()
			{
				Title = "Author history";
			}

			protected override Rect GetDefaultWindowRect(Rect screenRect)
			{
				//IL_0014: Unknown result type (might be due to invalid IL or missing references)
				return new Rect(80f, 80f, 350f, 350f);
			}

			protected override void OnEnable()
			{
				_controller = ((Component)MakerAPI.GetCharacterControl()).GetComponent<CardAuthorDataController>();
				base.OnEnable();
			}

			private void Update()
			{
				if (!MakerAPI.InsideAndLoaded)
				{
					Object.DestroyImmediate((Object)(object)this);
				}
			}

			protected override void DrawContents()
			{
				//IL_0040: Unknown result type (might be due to invalid IL or missing references)
				//IL_004c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0051: Unknown result type (might be due to invalid IL or missing references)
				GUILayout.Label("Character: " + ((ChaFile)(object)_controller.ChaFileControl).GetFancyCharacterName(), GUI.skin.box, IMGUIUtils.EmptyLayoutOptions);
				GUILayout.Label("This card was modified or resaved by following people:\n(in chronological order, starting from oldest edits)", IMGUIUtils.EmptyLayoutOptions);
				_scrollPos = GUILayout.BeginScrollView(_scrollPos, false, true, IMGUIUtils.EmptyLayoutOptions);
				GUILayout.BeginVertical(IMGUIUtils.EmptyLayoutOptions);
				int num = 0;
				foreach (string author in _controller.Authors)
				{
					num++;
					GUILayout.BeginHorizontal(GUI.skin.box, IMGUIUtils.EmptyLayoutOptions);
					_sb.Length = 0;
					_sb.Append('#');
					_sb.Append(num);
					if (num < 10)
					{
						_sb.Append(' ');
					}
					_sb.Append(' ');
					_sb.Append('\t');
					_sb.Append(author);
					GUILayout.Label(_sb.ToString(), (GUILayoutOption[])(object)new GUILayoutOption[1] { GUILayout.ExpandWidth(true) });
					GUILayout.EndHorizontal();
				}
				if (num == 0)
				{
					GUILayout.Label("This card has no author history", (GUILayoutOption[])(object)new GUILayoutOption[1] { GUILayout.ExpandWidth(true) });
				}
				GUILayout.EndVertical();
				GUILayout.EndScrollView();
			}
		}

		private const string DefaultNickname = "Anonymous";

		private const string GUID = "marco.authordata";

		private static ManualLogSource _logger;

		private static ConfigEntry<string> _nickname;

		private MakerText _authorText;

		private static readonly HashSet<char> _invalidChars = new HashSet<char>(Path.GetInvalidFileNameChars().Concat(new char[1] { '.' }));

		private static string CurrentNickname
		{
			get
			{
				string value = _nickname.Value;
				if (!string.IsNullOrEmpty(value))
				{
					return value;
				}
				return "Anonymous";
			}
		}

		private void Start()
		{
			if (KoikatuAPI.GetCurrentGameMode() != GameMode.Studio)
			{
				_logger = ((BaseUnityPlugin)this).Logger;
				MakerCardSave.RegisterNewCardSavePathModifier(null, FilenameModifier);
				_nickname = ((BaseUnityPlugin)this).Config.Bind<string>("", "Nickname", "Anonymous", "Your nickname that will be saved to your cards and used in the card filenames.");
				CharacterApi.RegisterExtraBehaviour<CardAuthorDataController>("marco.authordata");
				MakerAPI.RegisterCustomSubCategories += MakerAPI_RegisterCustomSubCategories;
				MakerAPI.ReloadCustomInterface += MakerApiOnReloadCustomInterface;
				MakerAPI.MakerExiting += MakerAPI_MakerExiting;
			}
		}

		private static string FilenameModifier(string currentCardName)
		{
			string result = currentCardName;
			try
			{
				if (currentCardName.EndsWith(".png"))
				{
					currentCardName = currentCardName.Substring(0, currentCardName.Length - 4);
				}
				ChaFileParameter fileParam = ((ChaInfo)MakerAPI.GetCharacterControl()).fileParam;
				string text = fileParam.fullname.Trim();
				if (text.Length == 0)
				{
					text = fileParam.nickname.Trim();
				}
				string text2 = "_" + text;
				if (CurrentNickname != "Anonymous")
				{
					text2 = text2 + "_" + CurrentNickname;
				}
				text2 = new string(text2.Select((char c) => (!_invalidChars.Contains(c)) ? c : '_').ToArray());
				return currentCardName + text2;
			}
			catch (Exception ex)
			{
				_logger.LogError((object)ex);
				return result;
			}
		}

		private static string GetAuthorsText()
		{
			string[] array = ((Component)MakerAPI.GetCharacterControl()).GetComponent<CardAuthorDataController>().Authors.ToArray();
			if (array.Length == 0)
			{
				return "Author history: [Empty]";
			}
			List<string> list = new List<string>(array.Length);
			foreach (string item in array.Reverse())
			{
				if (!list.Contains(item))
				{
					list.Add(item);
				}
			}
			string text = array[0];
			if (list.Count > 6)
			{
				list.RemoveRange(5, list.Count - 5);
				list.Add("...");
				list.Add(text);
			}
			else if (list[list.Count - 1] != text)
			{
				list.Add(text);
			}
			list.Reverse();
			return "Author history: " + string.Join(" > ", list.ToArray());
		}

		private void MakerAPI_MakerExiting(object sender, EventArgs e)
		{
			_authorText = null;
		}

		private void MakerAPI_RegisterCustomSubCategories(object sender, RegisterSubCategoriesEvent e)
		{
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_004c: Expected O, but got Unknown
			//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
			MakerCategory character = MakerConstants.Parameter.Character;
			_authorText = e.AddControl(new MakerText("Not loaded yet...", character, (BaseUnityPlugin)(object)this));
			((UnityEvent)e.AddControl(new MakerButton("Open full author history", character, (BaseUnityPlugin)(object)this)).OnClick).AddListener(new UnityAction(CardAuthorDataWindow.ToggleShowWindow));
			MakerTextbox tb = e.AddControl(new MakerTextbox(character, "Your nickname", "Anonymous", (BaseUnityPlugin)(object)this));
			tb.Value = CurrentNickname;
			ObservableExtensions.Subscribe<string>(tb.ValueChanged, (Action<string>)delegate(string s)
			{
				if (string.IsNullOrEmpty(s))
				{
					tb.Value = "Anonymous";
				}
				else
				{
					_nickname.Value = s;
				}
			});
			e.AddControl(new MakerText("Your nickname will be saved to the card and used in the card's filename. This setting is global.", character, (BaseUnityPlugin)(object)this)
			{
				TextColor = MakerText.ExplanationGray
			});
		}

		private void MakerApiOnReloadCustomInterface(object sender, EventArgs eventArgs)
		{
			if (_authorText != null)
			{
				string authorsText = GetAuthorsText();
				_authorText.Text = authorsText;
			}
		}

		private static int ReplacedParts(CharacterLoadFlags flags)
		{
			if (flags == null)
			{
				return 5;
			}
			bool[] source = new bool[5] { flags.Body, flags.Clothes, flags.Face, flags.Hair, flags.Parameters };
			return source.Sum((bool b) => b ? 1 : 0);
		}
	}
	internal static class Constants
	{
		public const string Version = "1.46.1";

		public const string GUID = "marco.kkapi";
	}
	/// <summary>
	/// Current gameplay mode the game is in
	/// </summary>
	public enum GameMode
	{
		/// <summary>
		/// Anywhere else, including main menu
		/// </summary>
		Unknown,
		/// <summary>
		/// Inside character maker (can be started from main menu or from class roster)
		/// </summary>
		Maker,
		/// <summary>
		/// Anywhere inside CharaStudio.exe
		/// </summary>
		Studio,
		/// <summary>
		/// Anywhere inside the main game.
		/// Includes everything after starting a new game from title screen and after loading a saved game.
		/// This means this includes story scenes, night menu, roaming around and h scenes inside story mode.
		/// This does not hoverwer include the character maker launched from within the class menu.
		/// </summary>
		MainGame
	}
	/// <summary>
	/// Represents a Wintab packet containing tablet input data such as position, pressure, and orientation.
	/// </summary>
	/// <remarks>
	/// <para>
	/// This structure maps directly to the Wintab PACKET structure and must maintain sequential layout
	/// with single-byte packing for correct COM interop with the Wintab driver.
	/// </para>
	/// <para>
	/// The fields included in this packet are determined by the <c>lcPktData</c> mask specified when
	/// opening the tablet context. Only fields corresponding to bits set in that mask will contain
	/// valid data.
	/// </para>
	/// </remarks>
	/// <seealso href="https://developer-docs.wacom.com/intuos-cintiq-business-702/docs/wintab-packet" />
	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	public struct Packet
	{
		/// <summary>
		/// Handle to the tablet context that generated this packet.
		/// </summary>
		public IntPtr Context;

		/// <summary>
		/// Status flags indicating the current state of the cursor relative to the context.
		/// </summary>
		/// <remarks>
		/// Bit 0 (TPS_PROXIMITY): Set when the cursor is within the context's input area.
		/// Bit 1 (TPS_QUEUE_ERR): Set if packets were lost due to queue overflow.
		/// Bit 2 (TPS_MARGIN): Set when the cursor is in the context's margin area.
		/// Bit 3 (TPS_GRAB): Set when the context has grabbed input exclusively.
		/// Bit 4 (TPS_INVERT): Set when the cursor is inverted (e.g., eraser end of stylus).
		/// </remarks>
		public uint Status;

		/// <summary>
		/// Timestamp of the packet in milliseconds, relative to Windows system time.
		/// </summary>
		public uint Time;

		/// <summary>
		/// Bitmask indicating which packet fields have changed since the previous packet.
		/// </summary>
		/// <remarks>
		/// Each bit corresponds to a PK_* field constant. This is useful for efficient
		/// change detection without comparing all field values.
		/// </remarks>
		public uint Changed;

		/// <summary>
		/// Unique serial number of the physical device generating the packet.
		/// </summary>
		/// <remarks>
		/// This value uniquely identifies the physical tool (stylus, airbrush, etc.) and
		/// persists across sessions, allowing applications to associate settings with specific tools.
		/// </remarks>
		public uint SerialNumber;

		/// <summary>
		/// Index of the cursor type currently in use.
		/// </summary>
		/// <remarks>
		/// This identifies which cursor (stylus tip, eraser, airbrush, etc.) generated
		/// the packet. Use <c>WTInfo</c> with <c>WTI_CURSORS</c> to query cursor capabilities.
		/// </remarks>
		public uint Cursor;

		/// <summary>
		/// Button state bitmask for the current cursor.
		/// </summary>
		/// <remarks>
		/// Each bit represents a button's state. The meaning of each bit depends on the
		/// cursor type and button mapping configuration.
		/// </remarks>
		public uint Buttons;

		/// <summary>
		/// X coordinate in tablet units.
		/// </summary>
		/// <remarks>
		/// The coordinate space is defined by the context's input area (<c>lcInOrgX</c>/<c>lcInExtX</c>)
		/// and may be scaled to output coordinates based on the context's output area settings.
		/// </remarks>
		public int X;

		/// <summary>
		/// Y coordinate in tablet units.
		/// </summary>
		/// <remarks>
		/// The coordinate space is defined by the context's input area (<c>lcInOrgY</c>/<c>lcInExtY</c>)
		/// and may be scaled to output coordinates based on the context's output area settings.
		/// </remarks>
		public int Y;

		/// <summary>
		/// Z coordinate (height above tablet surface) in tablet units.
		/// </summary>
		/// <remarks>
		/// Not all tablets support Z-axis input. Check device capabilities before relying on this value.
		/// </remarks>
		public int Z;

		/// <summary>
		/// Tip pressure value, typically ranging from 0 to the device's maximum pressure level.
		/// </summary>
		/// <remarks>
		/// Query <c>WTI_DEVICES</c> with <c>DVC_NPRESSURE</c> to determine the device's pressure range.
		/// A value of 0 typically indicates the stylus is hovering (not touching the surface).
		/// </remarks>
		public uint NormalPressure;

		/// <summary>
		/// Tangential (barrel) pressure for devices that support it, such as airbrushes.
		/// </summary>
		/// <remarks>
		/// This value represents the finger wheel position on airbrush-style devices.
		/// Query <c>WTI_DEVICES</c> with <c>DVC_TPRESSURE</c> to determine availability and range.
		/// </remarks>
		public float TangentPressure;

		/// <summary>
		/// Orientation of the cursor in 3D space (azimuth, altitude, and twist).
		/// </summary>
		/// <seealso cref="F:KKAPI.Packet.Orientation" />
		public Orientation Orientation;

		/// <summary>
		/// Rotation data for devices that support full 3D rotation tracking.
		/// </summary>
		/// <remarks>
		/// This is typically used by 3D input devices rather than standard styluses.
		/// </remarks>
		/// <seealso cref="F:KKAPI.Packet.Rotation" />
		public Rotation Rotation;
	}
	/// <summary>
	/// Represents the 3D orientation of a stylus or cursor relative to the tablet surface.
	/// </summary>
	/// <remarks>
	/// <para>
	/// Orientation data is commonly used for brush dynamics in drawing applications,
	/// allowing stroke width or opacity to vary based on pen tilt and rotation.
	/// </para>
	/// <para>
	/// Query <c>WTI_DEVICES</c> with <c>DVC_ORIENTATION</c> to determine the range
	/// and resolution of each axis for the connected device.
	/// </para>
	/// </remarks>
	public struct Orientation
	{
		/// <summary>
		/// Clockwise rotation of the cursor around the vertical axis, measured from the positive Y axis.
		/// </summary>
		/// <remarks>
		/// Typically reported in tenths of a degree, ranging from 0 to 3600.
		/// </remarks>
		public uint Azimuth;

		/// <summary>
		/// Angle of the cursor relative to the tablet surface.
		/// </summary>
		/// <remarks>
		/// A value representing perpendicular to the surface indicates the pen is upright.
		/// Lower values indicate increasing tilt. Typically reported in tenths of a degree.
		/// </remarks>
		public uint Altitude;

		/// <summary>
		/// Clockwise rotation of the cursor around its own axis.
		/// </summary>
		/// <remarks>
		/// Represents barrel rotation for styluses that support it. Typically reported
		/// in tenths of a degree, ranging from 0 to 3600.
		/// </remarks>
		public uint Twist;
	}
	/// <summary>
	/// Represents the 3D rotation of a tablet input device.
	/// </summary>
	/// <remarks>
	/// <para>
	/// This structure is used by devices that support full rotational tracking, such as
	/// 3D mice or specialized input devices. Standard styluses typically use
	/// <see cref="T:KKAPI.Orientation" /> instead.
	/// </para>
	/// <para>
	/// Values are reported in device-specific units. Query <c>WTI_DEVICES</c> with
	/// <c>DVC_ROTATION</c> to determine the range and resolution of each axis.
	/// </para>
	/// </remarks>
	public struct Rotation
	{
		/// <summary>
		/// Rotation around the lateral (side-to-side) axis.
		/// </summary>
		public uint Pitch;

		/// <summary>
		/// Rotation around the longitudinal (front-to-back) axis.
		/// </summary>
		public uint Roll;

		/// <summary>
		/// Rotation around the vertical axis.
		/// </summary>
		public uint Yaw;
	}
	public struct lcOut(int xOrg, int yOrg, int xExt, int yExt)
	{
		public int xOrg = xOrg;

		public int yOrg = yOrg;

		public int xExt = xExt;

		public int yExt = yExt;
	}
	/// <summary>
	/// Represents a tablet input device that utilizes WinTabAPI for digitizer integration.
	/// Provides functionality to interact with and manage the tablet state, including
	/// pressure sensitivity and packet data processing.
	/// </summary>
	internal class Tablet : IDisposable
	{
		/// <summary>
		/// Describes the range and characteristics of a tablet axis.
		/// </summary>
		/// <remarks>
		/// This structure maps to the Wintab AXIS structure, used to query device capabilities
		/// such as pressure range, coordinate extents, and tilt limits via <c>WTInfo</c>.
		/// </remarks>
		private struct Axis
		{
			/// <summary>
			/// Minimum value reported on this axis.
			/// </summary>
			public int Min;

			/// <summary>
			/// Maximum value reported on this axis.
			/// </summary>
			public int Max;

			/// <summary>
			/// Physical units of measurement for this axis.
			/// </summary>
			/// <remarks>
			/// Common values: <c>TU_NONE</c> (0), <c>TU_INCHES</c> (1), <c>TU_CENTIMETERS</c> (2), <c>TU_CIRCLE</c> (3).
			/// </remarks>
			public uint Units;

			/// <summary>
			/// Axis resolution in lines per physical unit (as specified by <see cref="F:KKAPI.Tablet.Axis.Units" />).
			/// </summary>
			/// <remarks>
			/// For dimensionless axes (e.g., pressure), this value indicates the number of discrete levels.
			/// </remarks>
			public int Resolution;
		}

		private struct LogContext
		{
			[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 40)]
			public string lcName;

			public uint lcOptions;

			public uint lcStatus;

			public uint lcLocks;

			public uint lcMsgBase;

			public uint lcDevice;

			public uint lcPktRate;

			public uint lcPktData;

			public uint lcPktMode;

			public uint lcMoveMask;

			public int lcBtnDnMask;

			public int lcBtnUpMask;

			public int lcInOrgX;

			public int lcInOrgY;

			public int lcInOrgZ;

			public int lcInExtX;

			public int lcInExtY;

			public int lcInExtZ;

			public int lcOutOrgX;

			public int lcOutOrgY;

			public int lcOutOrgZ;

			public int lcOutExtX;

			public int lcOutExtY;

			public int lcOutExtZ;

			public int lcSensX;

			public int lcSensY;

			public int lcSensZ;

			public bool lcSysMode;

			public int lcSysOrgX;

			public int lcSysOrgY;

			public int lcSysExtX;

			public int lcSysExtY;

			public int lcSysSensX;

			public int lcSysSensY;
		}

		private const uint WTI_INTERFACE = 1u;

		private const uint IFC_SPECVERSION = 1u;

		private const uint WTI_DEFCONTEXT = 3u;

		private const uint WTI_DEFSYSCTX = 4u;

		private const uint WTI_DEVICES = 100u;

		private const uint DVC_NPRESSURE = 15u;

		private const uint WTI_DDCTXS = 400u;

		private const uint CXO_SYSTEM = 1u;

		private const uint CXO_PEN = 2u;

		private const uint CXO_MESSAGES = 4u;

		private const uint PK_CONTEXT = 1u;

		private const uint PK_STATUS = 2u;

		private const uint PK_TIME = 4u;

		private const uint PK_CHANGED = 8u;

		private const uint PK_SERIAL_NUMBER = 16u;

		private const uint PK_CURSOR = 32u;

		private const uint PK_BUTTONS = 64u;

		private const uint PK_X = 128u;

		private const uint PK_Y = 256u;

		private const uint PK_Z = 512u;

		private const uint PK_NORMAL_PRESSURE = 1024u;

		private const uint PK_TANGENT_PRESSURE = 2048u;

		private const uint PK_ORIENTATION = 4096u;

		private const uint PK_ROTATION = 8192u;

		private IntPtr _context = IntPtr.Zero;

		private bool _isInitialized;

		private uint _maxPressure = 65535u;

		private readonly object _lockObject = new object();

		private const int MAX_PACKETS = 128;

		private int _packetSize;

		private int _bufferSize;

		private IntPtr _packetBuffer;

		/// <summary>
		/// Represents the maximum pressure threshold supported by the tablet's pressure-sensitive input.
		/// </summary>
		/// <remarks>
		/// This property provides the upper limit of the pressure sensitivity range for the associated
		/// tablet device. Applications can use this value to normalize or scale pressure input values,
		/// ensuring compatibility across devices with different sensitivity configurations.
		/// The value is determined by the tablet's hardware and cannot be modified programmatically.
		/// </remarks>
		public uint MaxPressure => _maxPressure;

		/// <summary>
		/// Indicates whether the tablet has been successfully initialized and is ready for use.
		/// </summary>
		/// <remarks>
		/// This property returns true if the tablet has been initialized through the <see cref="M:KKAPI.Tablet.Initialize(KKAPI.lcOut,System.UInt32,System.UInt32,System.UInt32,System.UInt32)" /> method
		/// and is in a state where it can process input and interact with digitizer functionalities.
		/// If false, the tablet has not been initialized or has been disposed, and any operations relying
		/// on the tablet's functionality may fail or raise errors.
		/// </remarks>
		public bool IsInitialized => _isInitialized;

		/// <summary>
		/// An event that is triggered when an exception occurs during the operation of the tablet device.
		/// </summary>
		/// <remarks>
		/// The event is invoked with an <see cref="T:System.Exception" /> object that contains details about the error.
		/// Consumers of this event can subscribe to handle errors gracefully and take appropriate actions.
		/// Common scenarios where this event may be triggered include failures during initialization,
		/// packet processing, or context configuration.
		/// </remarks>
		public event Action<Exception> OnError;

		[DllImport("Wintab32.dll", CharSet = CharSet.Auto)]
		private static extern bool WTInfoA(uint wCategory, uint nIndex, IntPtr lpOutput);

		[DllImport("Wintab32.dll", CharSet = CharSet.Auto)]
		private static extern uint WTInfoA(uint wCategory, uint nIndex, byte[] lpOutput);

		[DllImport("Wintab32.dll", CharSet = CharSet.Auto)]
		private static extern IntPtr WTOpenA(IntPtr hWnd, ref LogContext lpLogCtx, bool fEnable);

		[DllImport("Wintab32.dll", CharSet = CharSet.Auto)]
		private static extern bool WTClose(IntPtr hCtx);

		[DllImport("Wintab32.dll", CharSet = CharSet.Auto)]
		private static extern int WTPacketsGet(IntPtr hCtx, int cMaxPkts, IntPtr lpPkts);

		[DllImport("Wintab32.dll", CharSet = CharSet.Auto)]
		private static extern bool WTPacket(IntPtr hCtx, uint wSerial, IntPtr lpPkt);

		[DllImport("Wintab32.dll", CharSet = CharSet.Auto)]
		private static extern int WTQueueSizeGet(IntPtr hCtx);

		[DllImport("Wintab32.dll", CharSet = CharSet.Auto)]
		private static extern bool WTQueueSizeSet(IntPtr hCtx, int nPkts);

		[DllImport("Wintab32.dll", CharSet = CharSet.Auto)]
		private static extern bool WTGetA(IntPtr hCtx, ref LogContext lpLogCtx);

		[DllImport("user32.dll")]
		private static extern IntPtr GetActiveWindow();

		[DllImport("user32.dll")]
		private static extern IntPtr GetForegroundWindow();

		[DllImport("user32.dll")]
		private static extern IntPtr GetDesktopWindow();

		/// <summary>
		/// Initializes the Wintab tablet context with the specified output coordinates and options.
		/// </summary>
		/// <param name="lcCoords">
		/// Output coordinate mapping defining the origin and extent of the tablet's output space.
		/// </param>
		/// <param name="lco">
		/// Context options bitmask. Default is <c>5</c> (<c>CXO_SYSTEM | CXO_MESSAGES</c>).
		/// </param>
		/// <param name="lcpktMode">
		/// Packet mode flags specifying which data items are reported in relative mode.
		/// Default is <c>0</c> (all absolute).
		/// </param>
		/// <param name="lcmm">
		/// Movement mask specifying which packet data items generate move messages.
		/// Default is <c>1408</c> (<c>X | Y | BUTTONS</c>).
		/// </param>
		/// <param name="lcpktRate">
		/// Desired packet report rate in packets per second. Default is <c>100</c>.
		/// </param>
		/// <returns>
		/// <see langword="true" /> if the tablet context was successfully opened and initialized;
		/// <see langword="false" /> if Wintab is unavailable, context creation failed, or an error occurred.
		/// </returns>
		/// <remarks>
		/// <para>
		/// This method allocates an unmanaged packet buffer, retrieves the default digitizing context,
		/// configures it with the specified parameters, and opens the context. The context is bound
		/// to the current active or foreground window.
		/// </para>
		/// <para>
		/// The packet data mask (<c>lcPktData</c>) is set to <c>16383</c>, requesting all standard
		/// packet fields including position, pressure, orientation, and rotation.
		/// </para>
		/// <para>
		/// After opening, the method queries the actual context settings, sets the packet queue size
		/// to <see cref="F:KKAPI.Tablet.MAX_PACKETS" />, and retrieves the device's maximum pressure value for
		/// normalization.
		/// </para>
		/// <para>
		/// Call <see cref="M:KKAPI.Tablet.Dispose" /> to release resources when the tablet context is no longer needed.
		/// </para>
		/// <para>
		/// Any exceptions are caught and forwarded to the <see cref="E:KKAPI.Tablet.OnError" /> event handler.
		/// </para>
		/// </remarks>
		public bool Initialize(lcOut lcCoords, uint lco = 5u, uint lcpktMode = 0u, uint lcmm = 1408u, uint lcpktRate = 100u)
		{
			try
			{
				_packetSize = Marshal.SizeOf(typeof(Packet));
				_bufferSize = _packetSize * 128;
				_packetBuffer = Marshal.AllocHGlobal(_bufferSize);
				if (!IsWintabAvailable())
				{
					return false;
				}
				LogContext? defaultDigitizingContext = GetDefaultDigitizingContext();
				if (!defaultDigitizingContext.HasValue)
				{
					return false;
				}
				LogContext lpLogCtx = defaultDigitizingContext.Value;
				lpLogCtx.lcName = "WinTabReader";
				lpLogCtx.lcPktData = 16383u;
				lpLogCtx.lcOptions = lco;
				lpLogCtx.lcPktMode = lcpktMode;
				lpLogCtx.lcMoveMask = lcmm;
				lpLogCtx.lcPktRate = lcpktRate;
				lpLogCtx.lcOutOrgX = lcCoords.xOrg;
				lpLogCtx.lcOutOrgY = lcCoords.yOrg;
				lpLogCtx.lcOutExtX = lcCoords.xExt;
				lpLogCtx.lcOutExtY = lcCoords.yExt;
				IntPtr intPtr = GetActiveWindow();
				if (intPtr == IntPtr.Zero)
				{
					intPtr = GetForegroundWindow();
				}
				_context = WTOpenA(intPtr, ref lpLogCtx, fEnable: true);
				if (_context == IntPtr.Zero)
				{
					return false;
				}
				LogContext lpLogCtx2 = default(LogContext);
				WTGetA(_context, ref lpLogCtx2);
				WTQueueSizeSet(_context, 128);
				_maxPressure = GetMaxPressure();
				if (_maxPressure == 0)
				{
					_maxPressure = 32767u;
				}
				_isInitialized = true;
				return true;
			}
			catch (Exception obj)
			{
				this.OnError?.Invoke(obj);
				return false;
			}
		}

		/// <summary>
		/// Retrieves the most recent packet from the tablet context's queue, discarding older packets.
		/// </summary>
		/// <param name="data">
		/// When this method returns <see langword="true" />, contains the most recent packet from
		/// the queue. When this method returns <see langword="false" />, contains the default value.
		/// </param>
		/// <returns>
		/// <see langword="true" /> if a packet was retrieved; <see langword="false" /> if no packets
		/// were available, the tablet is not initialized, or an error occurred.
		/// </returns>
		/// <remarks>
		/// <para>
		/// This method drains all pending packets (up to <see cref="F:KKAPI.Tablet.MAX_PACKETS" />) and returns
		/// only the last one, which represents the most current tablet state. This is useful when
		/// only the latest position and pressure matter, such as for cursor display.
		/// </para>
		/// <para>
		/// For applications that need to process every packet (e.g., for accurate stroke rendering),
		/// use <see cref="M:KKAPI.Tablet.QueryMulti(KKAPI.Packet[]@)" /> instead.
		/// </para>
		/// <para>
		/// Any exceptions are caught and forwarded to the <see cref="E:KKAPI.Tablet.OnError" /> event handler.
		/// </para>
		/// </remarks>
		public bool Query(out Packet data)
		{
			data = default(Packet);
			if (!_isInitialized || _packetBuffer == IntPtr.Zero)
			{
				return false;
			}
			try
			{
				int num = WTPacketsGet(_context, 128, _packetBuffer);
				if (num > 0)
				{
					IntPtr ptr = new IntPtr(_packetBuffer.ToInt64() + (num - 1) * _packetSize);
					data = (Packet)Marshal.PtrToStructure(ptr, typeof(Packet));
					return true;
				}
			}
			catch (Exception obj)
			{
				this.OnError?.Invoke(obj);
			}
			return false;
		}

		/// <summary>
		/// Retrieves all pending packets from the tablet context's queue.
		/// </summary>
		/// <param name="data">
		/// When this method returns <see langword="true" />, contains an array of packets retrieved
		/// from the queue, or <see langword="null" /> if no packets were available. When this method
		/// returns <see langword="false" />, the value is <see langword="null" />.
		/// </param>
		/// <returns>
		/// <see langword="true" /> if the query succeeded (even if no packets were available);
		/// <see langword="false" /> if the tablet is not initialized or an error occurred.
		/// </returns>
		/// <remarks>
		/// <para>
		/// This method retrieves up to <see cref="F:KKAPI.Tablet.MAX_PACKETS" /> packets in a single call.
		/// If no packets are pending, the method returns <see langword="true" /> with
		/// <paramref name="data" /> set to <see langword="null" />.
		/// </para>
		/// <para>
		/// On older Unity versions (KK/PH targets), packets are copied using a manual loop due to
		/// the unavailability of <see cref="M:System.Buffer.MemoryCopy(System.Void*,System.Void*,System.Int64,System.Int64)" />. On newer targets, the native
		/// memory copy is used for better performance.
		/// </para>
		/// <para>
		/// Any exceptions are caught and forwarded to the <see cref="E:KKAPI.Tablet.OnError" /> event handler.
		/// </para>
		/// </remarks>
		public unsafe bool QueryMulti(out Packet[] data)
		{
			data = null;
			if (!_isInitialized || _packetBuffer == IntPtr.Zero)
			{
				return false;
			}
			try
			{
				int num = WTPacketsGet(_context, 128, _packetBuffer);
				if (num == 0)
				{
					return true;
				}
				data = new Packet[num];
				fixed (Packet* destination = data)
				{
					Buffer.MemoryCopy(_packetBuffer.ToPointer(), destination, num * _packetSize, num * _packetSize);
				}
				return true;
			}
			catch (Exception obj)
			{
				this.OnError?.Invoke(obj);
			}
			return false;
		}

		/// <summary>
		/// Checks whether the Wintab driver is installed and available on the system.
		/// </summary>
		/// <returns>
		/// <see langword="true" /> if Wintab is installed and responding; otherwise, <see langword="false" />.
		/// </returns>
		/// <remarks>
		/// This method calls <c>WTInfoA</c> with category and index set to zero, which queries
		/// whether the Wintab interface is present without retrieving any specific information.
		/// A <see cref="T:System.DllNotFoundException" /> or similar exception is caught and treated as
		/// Wintab being unavailable.
		/// </remarks>
		private bool IsWintabAvailable()
		{
			try
			{
				return WTInfoA(0u, 0u, IntPtr.Zero);
			}
			catch
			{
				return false;
			}
		}

		/// <summary>
		/// Retrieves the default digitizing context from the Wintab driver.
		/// </summary>
		/// <returns>
		/// A <see cref="T:KKAPI.Tablet.LogContext" /> containing the default context settings, or <see langword="null" />
		/// if no context could be retrieved.
		/// </returns>
		/// <remarks>
		/// <para>
		/// This method first attempts to retrieve the default digitizing context (<c>WTI_DEFCONTEXT</c>),
		/// which is optimized for drawing applications with full tablet resolution. If that fails,
		/// it falls back to the default system context (<c>WTI_DEFSYSCTX</c>), which maps tablet
		/// coordinates to screen coordinates.
		/// </para>
		/// <para>
		/// The returned context can be modified and passed to <c>WTOpen</c> to create a tablet context
		/// tailored to the application's needs.
		/// </para>
		/// <para>
		/// Any exceptions are caught and forwarded to the <see cref="E:KKAPI.Tablet.OnError" /> event handler.
		/// </para>
		/// </remarks>
		private LogContext? GetDefaultDigitizingContext()
		{
			try
			{
				byte[] array = new byte[Marshal.SizeOf(typeof(LogContext))];
				uint num = WTInfoA(3u, 0u, array);
				if (num == 0)
				{
					num = WTInfoA(4u, 0u, array);
				}
				if (num != 0)
				{
					IntPtr intPtr = Marshal.AllocHGlobal(array.Length);
					try
					{
						Marshal.Copy(array, 0, intPtr, array.Length);
						return (LogContext)Marshal.PtrToStructure(intPtr, typeof(LogContext));
					}
					finally
					{
						Marshal.FreeHGlobal(intPtr);
					}
				}
			}
			catch (Exception obj)
			{
				this.OnError?.Invoke(obj);
			}
			return null;
		}

		/// <summary>
		/// Queries the tablet device for its maximum tip pressure level.
		/// </summary>
		/// <returns>
		/// The maximum pressure value supported by the device, or <see cref="F:System.UInt16.MaxValue" />
		/// as a fallback if the query fails.
		/// </returns>
		/// <remarks>
		/// <para>
		/// This method queries <c>WTI_DEVICES</c> with <c>DVC_NPRESSURE</c> to retrieve the
		/// pressure axis capabilities. The returned <see cref="F:KKAPI.Tablet.Axis.Max" /> value represents
		/// the maximum pressure the device can report.
		/// </para>
		/// <para>
		/// The returned value is used to normalize pressure readings from <see cref="F:KKAPI.Packet.NormalPressure" />
		/// into a 0.0–1.0 range for application use.
		/// </para>
		/// <para>
		/// If the query fails or returns an invalid value, <see cref="F:System.UInt16.MaxValue" /> (65535) is
		/// returned as a reasonable default for most modern tablets.
		/// </para>
		/// <para>
		/// Any exceptions are caught and forwarded to the <see cref="E:KKAPI.Tablet.OnError" /> event handler.
		/// </para>
		/// </remarks>
		private uint GetMaxPressure()
		{
			try
			{
				byte[] array = new byte[Marshal.SizeOf(typeof(Axis))];
				if (WTInfoA(100u, 15u, array) != 0)
				{
					IntPtr intPtr = Marshal.AllocHGlobal(array.Length);
					try
					{
						Marshal.Copy(array, 0, intPtr, array.Length);
						Axis axis = (Axis)Marshal.PtrToStructure(intPtr, typeof(Axis));
						if (axis.Max > 0)
						{
							return (uint)axis.Max;
						}
					}
					finally
					{
						Marshal.FreeHGlobal(intPtr);
					}
				}
			}
			catch (Exception obj)
			{
				this.OnError?.Invoke(obj);
			}
			return 65535u;
		}

		/// <summary>
		/// Releases all resources used by this tablet context.
		/// </summary>
		/// <remarks>
		/// <para>
		/// This method closes the Wintab context handle and frees the unmanaged packet buffer.
		/// After disposal, the instance cannot be reused and all query methods will return failure.
		/// </para>
		/// <para>
		/// This method is safe to call multiple times. Any exceptions from <c>WTClose</c> are
		/// silently ignored to ensure cleanup completes.
		/// </para>
		/// <para>
		/// <see cref="M:System.GC.SuppressFinalize(System.Object)" /> is called to prevent redundant finalization if the
		/// object was disposed explicitly.
		/// </para>
		/// </remarks>
		public void Dispose()
		{
			if (_context != IntPtr.Zero)
			{
				try
				{
					WTClose(_context);
				}
				catch
				{
				}
				_context = IntPtr.Zero;
			}
			_isInitialized = false;
			if (_packetBuffer != IntPtr.Zero)
			{
				Marshal.FreeHGlobal(_packetBuffer);
			}
			GC.SuppressFinalize(this);
		}

		~Tablet()
		{
			Dispose();
		}
	}
	/// <summary>
	/// Game-agnostic version of Manager.Scene. It allows using the same code in all games without any #if directives.
	/// </summary>
	public static class SceneApi
	{
		/// <summary>
		/// Get name of the currently loaded overlay scene (eg. exit game box, config, confirmation dialogs).
		/// </summary>
		public static string GetAddSceneName()
		{
			return Scene.AddSceneName;
		}

		/// <summary>
		/// Get name of the currently loaded game scene (eg. maker, h, adv).
		/// </summary>
		public static string GetLoadSceneName()
		{
			return Scene.LoadSceneName;
		}

		/// <summary>
		/// True if loading screen is being displayed, or if screen is currently fading in or out.
		/// </summary>
		public static bool GetIsNowLoadingFade()
		{
			return Scene.IsNowLoadingFade;
		}

		/// <summary>
		/// True if loading screen is being displayed.
		/// </summary>
		public static bool GetIsNowLoading()
		{
			return Scene.IsNowLoading;
		}

		/// <summary>
		/// True if screen is currently fading in or out.
		/// </summary>
		public static bool GetIsFadeNow()
		{
			return Scene.IsFadeNow;
		}

		/// <summary>
		/// True if a dialog box or some other overlapping menu is shown (e.g. exit dialog after pressing esc).
		/// </summary>
		public static bool GetIsOverlap()
		{
			return Scene.IsOverlap;
		}
	}
	/// <summary>
	/// ChaReference.RefObjKey alternative that's safe to use in all versions of KK.
	/// Why: Everything below CORRECT_HAND_R changed its int value in darkness vs other versions of the game, so if you
	/// compile with darkness dll you will unexpectedly get a different enum value in games without darkness.
	/// This isn't necessary in KKS, but it does work in case your code targets both KK and KKS.
	/// Only values present in all game versions are provided (the lowest common denominator being KK without Dankness).
	/// </summary>
	public static class UniversalRefObjKey
	{
		public static readonly RefObjKey HeadParent;

		public static readonly RefObjKey HairParent;

		public static readonly RefObjKey a_n_hair_pony;

		public static readonly RefObjKey a_n_hair_twin_L;

		public static readonly RefObjKey a_n_hair_twin_R;

		public static readonly RefObjKey a_n_hair_pin;

		public static readonly RefObjKey a_n_hair_pin_R;

		public static readonly RefObjKey a_n_headtop;

		public static readonly RefObjKey a_n_headflont;

		public static readonly RefObjKey a_n_head;

		public static readonly RefObjKey a_n_headside;

		public static readonly RefObjKey a_n_megane;

		public static readonly RefObjKey a_n_earrings_L;

		public static readonly RefObjKey a_n_earrings_R;

		public static readonly RefObjKey a_n_nose;

		public static readonly RefObjKey a_n_mouth;

		public static readonly RefObjKey a_n_neck;

		public static readonly RefObjKey a_n_bust_f;

		public static readonly RefObjKey a_n_bust;

		public static readonly RefObjKey a_n_nip_L;

		public static readonly RefObjKey a_n_nip_R;

		public static readonly RefObjKey a_n_back;

		public static readonly RefObjKey a_n_back_L;

		public static readonly RefObjKey a_n_back_R;

		public static readonly RefObjKey a_n_waist;

		public static readonly RefObjKey a_n_waist_f;

		public static readonly RefObjKey a_n_waist_b;

		public static readonly RefObjKey a_n_waist_L;

		public static readonly RefObjKey a_n_waist_R;

		public static readonly RefObjKey a_n_leg_L;

		public static readonly RefObjKey a_n_leg_R;

		public static readonly RefObjKey a_n_knee_L;

		public static readonly RefObjKey a_n_knee_R;

		public static readonly RefObjKey a_n_ankle_L;

		public static readonly RefObjKey a_n_ankle_R;

		public static readonly RefObjKey a_n_heel_L;

		public static readonly RefObjKey a_n_heel_R;

		public static readonly RefObjKey a_n_shoulder_L;

		public static readonly RefObjKey a_n_shoulder_R;

		public static readonly RefObjKey a_n_elbo_L;

		public static readonly RefObjKey a_n_elbo_R;

		public static readonly RefObjKey a_n_arm_L;

		public static readonly RefObjKey a_n_arm_R;

		public static readonly RefObjKey a_n_wrist_L;

		public static readonly RefObjKey a_n_wrist_R;

		public static readonly RefObjKey a_n_hand_L;

		public static readonly RefObjKey a_n_hand_R;

		public static readonly RefObjKey a_n_ind_L;

		public static readonly RefObjKey a_n_ind_R;

		public static readonly RefObjKey a_n_mid_L;

		public static readonly RefObjKey a_n_mid_R;

		public static readonly RefObjKey a_n_ring_L;

		public static readonly RefObjKey a_n_ring_R;

		public static readonly RefObjKey a_n_dan;

		public static readonly RefObjKey a_n_kokan;

		public static readonly RefObjKey a_n_ana;

		public static readonly RefObjKey k_f_handL_00;

		public static readonly RefObjKey k_f_handR_00;

		public static readonly RefObjKey k_f_shoulderL_00;

		public static readonly RefObjKey k_f_shoulderR_00;

		public static readonly RefObjKey ObjEyeline;

		public static readonly RefObjKey ObjEyelineLow;

		public static readonly RefObjKey ObjEyebrow;

		public static readonly RefObjKey ObjNoseline;

		public static readonly RefObjKey ObjEyeL;

		public static readonly RefObjKey ObjEyeR;

		public static readonly RefObjKey ObjEyeWL;

		public static readonly RefObjKey ObjEyeWR;

		public static readonly RefObjKey ObjFace;

		public static readonly RefObjKey ObjDoubleTooth;

		public static readonly RefObjKey ObjBody;

		public static readonly RefObjKey ObjNip;

		public static readonly RefObjKey N_FaceSpecial;

		public static readonly RefObjKey CORRECT_ARM_L;

		public static readonly RefObjKey CORRECT_ARM_R;

		public static readonly RefObjKey CORRECT_HAND_L;

		public static readonly RefObjKey CORRECT_HAND_R;

		public static readonly RefObjKey S_ANA;

		public static readonly RefObjKey S_TongueF;

		public static readonly RefObjKey S_TongueB;

		public static readonly RefObjKey S_Son;

		public static readonly RefObjKey S_SimpleTop;

		public static readonly RefObjKey S_SimpleBody;

		public static readonly RefObjKey S_SimpleTongue;

		public static readonly RefObjKey S_MNPA;

		public static readonly RefObjKey S_MNPB;

		public static readonly RefObjKey S_MOZ_ALL;

		public static readonly RefObjKey S_GOMU;

		public static readonly RefObjKey S_CTOP_T_DEF;

		public static readonly RefObjKey S_CTOP_T_NUGE;

		public static readonly RefObjKey S_CTOP_B_DEF;

		public static readonly RefObjKey S_CTOP_B_NUGE;

		public static readonly RefObjKey S_CBOT_T_DEF;

		public static readonly RefObjKey S_CBOT_T_NUGE;

		public static readonly RefObjKey S_CBOT_B_DEF;

		public static readonly RefObjKey S_CBOT_B_NUGE;

		public static readonly RefObjKey S_UWT_T_DEF;

		public static readonly RefObjKey S_UWT_T_NUGE;

		public static readonly RefObjKey S_UWT_B_DEF;

		public static readonly RefObjKey S_UWT_B_NUGE;

		public static readonly RefObjKey S_UWB_T_DEF;

		public static readonly RefObjKey S_UWB_T_NUGE;

		public static readonly RefObjKey S_UWB_B_DEF;

		public static readonly RefObjKey S_UWB_B_NUGE;

		public static readonly RefObjKey S_UWB_B_NUGE2;

		public static readonly RefObjKey S_PANST_DEF;

		public static readonly RefObjKey S_PANST_NUGE;

		public static readonly RefObjKey S_TPARTS_00_DEF;

		public static readonly RefObjKey S_TPARTS_00_NUGE;

		public static readonly RefObjKey S_TPARTS_01_DEF;

		public static readonly RefObjKey S_TPARTS_01_NUGE;

		public static readonly RefObjKey S_TPARTS_02_DEF;

		public static readonly RefObjKey S_TPARTS_02_NUGE;

		public static readonly RefObjKey ObjBraDef;

		public static readonly RefObjKey ObjBraNuge;

		public static readonly RefObjKey ObjInnerDef;

		public static readonly RefObjKey ObjInnerNuge;

		public static readonly RefObjKey S_TEARS_01;

		public static readonly RefObjKey S_TEARS_02;

		public static readonly RefObjKey S_TEARS_03;

		public static readonly RefObjKey N_EyeBase;

		public static readonly RefObjKey N_Hitomi;

		public static readonly RefObjKey N_Gag00;

		public static readonly RefObjKey N_Gag01;

		public static readonly RefObjKey N_Gag02;

		public static readonly RefObjKey DB_SKIRT_TOP;

		public static readonly RefObjKey DB_SKIRT_TOPA;

		public static readonly RefObjKey DB_SKIRT_TOPB;

		public static readonly RefObjKey DB_SKIRT_BOT;

		public static readonly RefObjKey F_ADJUSTWIDTHSCALE;

		public static readonly RefObjKey A_ROOTBONE;

		public static readonly RefObjKey BUSTUP_TARGET;

		public static readonly RefObjKey NECK_LOOK_TARGET;

		static UniversalRefObjKey()
		{
			FieldInfo[] fields = typeof(UniversalRefObjKey).GetFields(BindingFlags.Static | BindingFlags.Public);
			foreach (FieldInfo fieldInfo in fields)
			{
				fieldInfo.SetValue(null, Enum.Parse(typeof(RefObjKey), fieldInfo.Name));
			}
		}
	}
	internal static class Constants2
	{
		public const string NativeHelperFilename = "KKSAPI.NativeHelper.dll";
	}
}
namespace KKAPI.Studio
{
	/// <summary>
	/// Event argument used for when texture save type for scenes is changed
	/// </summary>
	public sealed class SceneTextureSaveTypeChangedEventArgs : EventArgs
	{
		/// <summary>
		/// The new state of the setting
		/// </summary>
		public SceneTextureSaveType NewSetting { get; }

		public SceneTextureSaveTypeChangedEventArgs(SceneTextureSaveType saveType)
		{
			NewSetting = saveType;
		}
	}
	/// <summary>
	/// Options for the type of texture saving that plugins should use in Studio.
	/// </summary>
	public enum SceneTextureSaveType
	{
		/// <summary>
		/// Textures should be bundled with the scene.
		/// </summary>
		Bundled,
		/// <summary>
		/// Textures should be deduped between different Chara and SceneControllers.
		/// </summary>
		Deduped,
		/// <summary>
		/// Textures should be saved separately from the scene in a local folder.
		/// </summary>
		Local
	}
	/// <summary>
	/// API for global toggling of locally saved textures in Studio.
	/// The module is only activated if Activate is called, SaveType is read / set, or if an action is registered to SaveTypeChangedEvent.
	/// </summary>
	public static class SceneLocalTextures
	{
		private class ToggleValidator : MonoBehaviour
		{
			private List<Toggle> toggles;

			public void Register(List<Toggle> toggles)
			{
				this.toggles = toggles;
			}

			private void OnEnable()
			{
				if (toggles == null)
				{
					return;
				}
				foreach (SceneTextureSaveType value in Enum.GetValues(typeof(SceneTextureSaveType)))
				{
					Toggle val = toggles[(int)value];
					if ((Object)(object)val != (Object)null && SaveType == value && !val.isOn)
					{
						val.isOn = true;
					}
				}
			}
		}

		/// <summary>
		/// Fired whenever SaveType changes
		/// </summary>
		public static EventHandler<SceneTextureSaveTypeChangedEventArgs> SaveTypeChangedEvent;

		private static bool oldBrowserFolders;

		private static bool saveTypeChanging;

		private static readonly Harmony harmony;

		/// <summary>
		/// The type of texture saving that plugins should use
		/// </summary>
		public static SceneTextureSaveType SaveType
		{
			get
			{
				if (!CharaLocalTextures.EnableLocalTextureSupport.Value)
				{
					return SceneTextureSaveType.Bundled;
				}
				return ConfTexSaveType.Value;
			}
			set
			{
				if (ConfTexSaveType.Value != value)
				{
					ConfTexSaveType.Value = value;
				}
			}
		}

		internal static ConfigEntry<SceneTextureSaveType> ConfTexSaveType { get; set; }

		/// <summary>
		/// Activates the LocalTextures API
		/// </summary>
		public static bool Activate()
		{
			try
			{
				CharaTextureSaveType saveType = CharaLocalTextures.SaveType;
			}
			catch
			{
				return false;
			}
			return true;
		}

		static SceneLocalTextures()
		{
			//IL_0043: Unknown result type (might be due to invalid IL or missing references)
			//IL_004d: Expected O, but got Unknown
			string text = "Whether external textures used by plugins should be bundled with the scene, deduped and then saved to the scene, or saved to a local folder.\nWARNING: Scenes with deduped textures save some space but cannot be loaded by earlier plugin versions. Scenes with local textures save more space but cannot be shared.";
			ConfTexSaveType = ((BaseUnityPlugin)KoikatuAPI.Instance).Config.Bind<SceneTextureSaveType>("Local Textures", "Scene Save Type", SceneTextureSaveType.Bundled, new ConfigDescription(text, (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					IsAdvanced = true,
					Order = 1
				}
			}));
			ConfTexSaveType.SettingChanged += OnSaveTypeChanged;
			if (StudioAPI.InsideStudio)
			{
				harmony = Harmony.CreateAndPatchAll(typeof(SceneLocalTextures), (string)null);
			}
			((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(CheckFolderBrowsersLater());
			CharaLocalTextures.SaveType.ToString();
			static IEnumerator CheckFolderBrowsersLater()
			{
				yield return null;
				if (Chainloader.PluginInfos.TryGetValue("marco.FolderBrowser", out var value))
				{
					Version version = value.Metadata.Version;
					if (version.Major < 3 || (version.Major == 3 && version.Minor < 1))
					{
						oldBrowserFolders = true;
					}
				}
			}
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(SceneLoadScene), "Awake")]
		private static void SetupUI(SceneLoadScene __instance)
		{
			if (CharaLocalTextures.EnableLocalTextureSupport.Value)
			{
				SetupUIPanel(__instance);
			}
		}

		private static GameObject SetupUIPanel(SceneLoadScene root)
		{
			//IL_0051: Unknown result type (might be due to invalid IL or missing references)
			//IL_005b: Expected O, but got Unknown
			//IL_0153: Unknown result type (might be due to invalid IL or missing references)
			//IL_015a: Expected O, but got Unknown
			//IL_0263: Unknown result type (might be due to invalid IL or missing references)
			//IL_026a: Expected O, but got Unknown
			//IL_02a5: Unknown result type (might be due to invalid IL or missing references)
			//IL_0380: Unknown result type (might be due to invalid IL or missing references)
			//IL_038a: Expected O, but got Unknown
			string content = "Texture Save Type";
			string content2 = "Scenes with deduped textures save some storage space but cannot be loaded by earlier plugin versions.\nScenes with local textures save more storage space but cannot be shared.";
			TextMeshProUGUI fontSource = Object.FindObjectOfType<TextMeshProUGUI>();
			GameObject localSave = new GameObject("localSave", new Type[3]
			{
				typeof(RectTransform),
				typeof(ToggleGroup),
				typeof(Image)
			});
			localSave.transform.SetParent(((Component)((Component)((Component)((Component)root).transform).GetComponentInChildren<StudioNode>(true)).GetComponentInParent<Canvas>()).transform);
			localSave.GetComponent<Image>().sprite = MakeSprite("local-frame.png", 12);
			localSave.GetComponent<Image>().type = (Type)1;
			if (oldBrowserFolders)
			{
				SetTfProps(localSave.GetComponent<RectTransform>(), 0f, 1f, 0f, 1f, 940f, -225f, 1420f, -50f);
			}
			else
			{
				SetTfProps(localSave.GetComponent<RectTransform>(), 0f, 1f, 0f, 1f, 195f, -225f, 675f, -50f);
			}
			GameObject val = new GameObject("title", new Type[1] { typeof(RectTransform) });
			val.transform.SetParent(localSave.transform);
			SetupText(val, content, (TextAlignmentOptions)257, 24);
			SetTfProps(val.GetComponent<RectTransform>(), 0f, 1f, 1f, 1f, 12f, -48f, 0f, -5f);
			ToggleGroup tglGrp = localSave.GetComponent<ToggleGroup>();
			tglGrp.RegisterToggle(CreateCheck("tglBundled", "Bundled", -80f, -48f));
			tglGrp.RegisterToggle(CreateCheck("tglDeduped", "Deduped", -120f, -88f));
			tglGrp.RegisterToggle(CreateCheck("tglLocal", "Local", -160f, -128f));
			GameObject val2 = new GameObject("warning", new Type[1] { typeof(RectTransform) });
			val2.transform.SetParent(localSave.transform);
			TextMeshProUGUI val3 = SetupText(val2, content2, (TextAlignmentOptions)257);
			((Graphic)val3).color = new Color(1f, 0.3f, 0.3f);
			SetTfProps(val2.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 138f, 8f, -10f, -46f);
			SetLayers(localSave.transform);
			ToggleValidator toggleValidator = localSave.AddComponent<ToggleValidator>();
			List<Toggle> toggles = new List<Toggle>();
			foreach (SceneTextureSaveType option in Enum.GetValues(typeof(SceneTextureSaveType)))
			{
				Toggle component = ((Component)localSave.transform.GetChild((int)(1 + option))).GetComponent<Toggle>();
				component.isOn = SaveType == option;
				component.onValueChanged = new ToggleEvent();
				((UnityEvent<bool>)(object)component.onValueChanged).AddListener((UnityAction<bool>)delegate(bool x)
				{
					if (x && !saveTypeChanging)
					{
						SaveType = option;
					}
				});
				toggles.Add(component);
			}
			toggleValidator.Register(toggles);
			SaveTypeChangedEvent = (EventHandler<SceneTextureSaveTypeChangedEventArgs>)Delegate.Combine(SaveTypeChangedEvent, (EventHandler<SceneTextureSaveTypeChangedEventArgs>)delegate(object x, SceneTextureSaveTypeChangedEventArgs y)
			{
				if (toggles == null)
				{
					return;
				}
				SceneTextureSaveType newSetting = y.NewSetting;
				foreach (SceneTextureSaveType value in Enum.GetValues(typeof(SceneTextureSaveType)))
				{
					if (toggles.Count < (int)(1 + value))
					{
						break;
					}
					Toggle val4 = toggles[(int)value];
					if ((Object)(object)val4 != (Object)null && newSetting == value && !val4.isOn && ((Behaviour)val4).isActiveAndEnabled)
					{
						val4.isOn = true;
					}
				}
			});
			return localSave;
			Toggle CreateCheck(string name, string checkName, float f, float h)
			{
				//IL_002e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0034: Expected O, but got Unknown
				//IL_0086: Unknown result type (might be due to invalid IL or missing references)
				//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
				//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
				//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
				//IL_00e7: Expected O, but got Unknown
				//IL_0175: Unknown result type (might be due to invalid IL or missing references)
				//IL_017b: Expected O, but got Unknown
				//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
				//IL_0203: Expected O, but got Unknown
				GameObject val4 = new GameObject(name, new Type[3]
				{
					typeof(RectTransform),
					typeof(Image),
					typeof(Toggle)
				});
				val4.transform.SetParent(localSave.transform);
				SetTfProps(val4.GetComponent<RectTransform>(), 0f, 1f, 0f, 1f, 8f, f, 128f, h);
				((Graphic)val4.GetComponent<Image>()).color = Color.clear;
				Toggle component2 = val4.GetComponent<Toggle>();
				component2.group = tglGrp;
				Navigation navigation = default(Navigation);
				((Navigation)(ref navigation)).mode = (Mode)0;
				((Selectable)component2).navigation = navigation;
				GameObject val5 = new GameObject("rb_back", new Type[2]
				{
					typeof(RectTransform),
					typeof(Image)
				});
				val5.transform.SetParent(((Component)val4.transform).transform);
				SetTfProps(val5.GetComponent<RectTransform>(), 0f, 0f, 0f, 1f, 0f, 0f, 32f, 0f);
				val5.GetComponent<Image>().sprite = MakeSprite("local-back.png", 0);
				GameObject val6 = new GameObject("rb_check", new Type[2]
				{
					typeof(RectTransform),
					typeof(Image)
				});
				val6.transform.SetParent(((Component)val5.transform).transform);
				SetTfProps(val6.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 0f, 0f, 0f, 0f);
				val6.GetComponent<Image>().sprite = MakeSprite("local-check.png", 0);
				GameObject val7 = new GameObject("text", new Type[1] { typeof(RectTransform) });
				val7.transform.SetParent(val4.transform);
				SetupText(val7, checkName, (TextAlignmentOptions)513);
				SetTfProps(val7.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 36f, 0f, 0f, 0f);
				component2.graphic = (Graphic)(object)val6.GetComponent<Image>();
				return component2;
			}
			TextMeshProUGUI SetupText(GameObject go, string text, TextAlignmentOptions alignment = (TextAlignmentOptions)513, int maxSize = 16)
			{
				//IL_0043: Unknown result type (might be due to invalid IL or missing references)
				TextMeshProUGUI orAddComponent = NullCheck.GetOrAddComponent<TextMeshProUGUI>(go);
				if ((Object)(object)fontSource != (Object)null)
				{
					((TMP_Text)orAddComponent).font = ((TMP_Text)fontSource).font;
				}
				((TMP_Text)orAddComponent).enableAutoSizing = true;
				((TMP_Text)orAddComponent).fontSizeMin = 10f;
				((TMP_Text)orAddComponent).fontSizeMax = maxSize;
				((TMP_Text)orAddComponent).alignment = alignment;
				((TMP_Text)orAddComponent).text = text;
				return orAddComponent;
			}
		}

		private static void SetTfProps(RectTransform tf, float a, float b, float c, float d, float e, float f, float g, float h, Vector3? scale = null)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			((Transform)tf).localScale = Vector3.one;
			tf.anchorMin = new Vector2(a, b);
			tf.anchorMax = new Vector2(c, d);
			tf.offsetMin = new Vector2(e, f);
			tf.offsetMax = new Vector2(g, h);
			if (scale.HasValue)
			{
				((Transform)tf).localScale = scale.Value;
			}
		}

		private static void SetLayers(Transform rootTransform)
		{
			((Component)rootTransform).gameObject.layer = 5;
			for (int i = 0; i < rootTransform.childCount; i++)
			{
				SetLayers(rootTransform.GetChild(i));
			}
		}

		private static Sprite MakeSprite(string file, int border)
		{
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0048: Unknown result type (might be due to invalid IL or missing references)
			//IL_0054: Unknown result type (might be due to invalid IL or missing references)
			Texture2D val = ResourceUtils.GetEmbeddedResource(file).LoadTexture((TextureFormat)5);
			Vector2 val2 = default(Vector2);
			((Vector2)(ref val2))..ctor((float)((Texture)val).width, (float)((Texture)val).height);
			Rect val3 = default(Rect);
			((Rect)(ref val3))..ctor(Vector2.zero, val2);
			Vector4 val4 = default(Vector4);
			((Vector4)(ref val4))..ctor((float)border, (float)border, (float)border, (float)border);
			return Sprite.Create(val, val3, val2 / 2f, 100f, 0u, (SpriteMeshType)0, val4);
		}

		private static void OnSaveTypeChanged(object x, EventArgs y)
		{
			saveTypeChanging = true;
			ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
			eventLogger.Begin("SaveTypeChangedEvent", "");
			SaveTypeChangedEvent.SafeInvokeWithLogging(delegate(EventHandler<SceneTextureSaveTypeChangedEventArgs> handler)
			{
				handler(null, new SceneTextureSaveTypeChangedEventArgs(SaveType));
			}, "SaveTypeChangedEvent", eventLogger);
			eventLogger.End();
			saveTypeChanging = false;
		}
	}
	/// <summary>
	/// Provides a way to add custom menu items to CharaStudio, and gives useful methods for interfacing with the studio.
	/// </summary>
	public static class StudioAPI
	{
		private static class Hooks
		{
			public static void SetupHooks()
			{
				Harmony.CreateAndPatchAll(typeof(Hooks), (string)null);
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(MPCharCtrl), "OnClickRoot", new Type[] { typeof(int) })]
			public static void OnClickRoot(int _idx, OCIChar ___m_OCIChar)
			{
				((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(DelayedUpdateTrigger());
				IEnumerator DelayedUpdateTrigger()
				{
					yield return CoroutineUtils.WaitForEndOfFrame;
					if (_idx == 0)
					{
						foreach (CurrentStateCategory customCurrentStateCategory in _customCurrentStateCategories)
						{
							customCurrentStateCategory.UpdateInfo(___m_OCIChar);
						}
					}
				}
			}
		}

		private static readonly List<CurrentStateCategory> _customCurrentStateCategories = new List<CurrentStateCategory>();

		private static GameObject _customStateRoot;

		/// <summary>
		/// True if we are currently inside CharaStudio.exe
		/// </summary>
		public static bool InsideStudio { get; private set; }

		/// <summary>
		/// True inside studio after it finishes loading the interface (when the starting loading screen finishes), 
		/// right before custom controls are created.
		/// </summary>
		public static bool StudioLoaded { get; private set; }

		/// <summary>
		/// Fires once after studio finished loading the interface, right before custom controls are created.
		/// </summary>
		public static event EventHandler StudioLoadedChanged;

		/// <summary>
		/// Add a new custom category to the Anim &gt; CurrentState tab in the studio top-left menu.
		/// Can use this at any point.
		/// </summary>
		[Obsolete("Use GetOrCreateCurrentStateCategory instead")]
		public static void CreateCurrentStateCategory(CurrentStateCategory category)
		{
			if (category == null)
			{
				throw new ArgumentNullException("category");
			}
			if (!InsideStudio)
			{
				KoikatuAPI.Logger.LogDebug((object)"Tried to run StudioAPI.CreateCurrentStateCategory outside of studio!");
				return;
			}
			if (StudioLoaded)
			{
				CreateCategory(category);
			}
			_customCurrentStateCategories.Add(category);
		}

		/// <summary>
		/// Add a new custom category to the Anim &gt; CurrentState tab in the studio top-left menu.
		/// Can use this at any point. Always returns null outside of studio.
		/// If the name is empty or null, the Misc/Other category is returned.
		/// </summary>
		public static CurrentStateCategory GetOrCreateCurrentStateCategory(string name)
		{
			if (!InsideStudio)
			{
				KoikatuAPI.Logger.LogDebug((object)"Tried to run StudioAPI.CreateCurrentStateCategory outside of studio!");
				return null;
			}
			if (string.IsNullOrEmpty(name))
			{
				name = "Misc/Other";
			}
			CurrentStateCategory currentStateCategory = _customCurrentStateCategories.FirstOrDefault((CurrentStateCategory x) => x.CategoryName == name);
			if (currentStateCategory != null)
			{
				return currentStateCategory;
			}
			CurrentStateCategory currentStateCategory2 = new CurrentStateCategory(name);
			if (StudioLoaded)
			{
				CreateCategory(currentStateCategory2);
			}
			_customCurrentStateCategories.Add(currentStateCategory2);
			return currentStateCategory2;
		}

		/// <summary>
		/// Get all instances of this controller that belong to characters that are selected in Studio's Workspace.
		/// </summary>
		public static IEnumerable<T> GetSelectedControllers<T>() where T : CharaCustomFunctionController
		{
			return from x in GetSelectedCharacters().Select(delegate(OCIChar x)
				{
					ChaControl chaControl = x.GetChaControl();
					return (chaControl == null) ? null : ((Component)chaControl).GetComponent<T>();
				})
				where (Object)(object)x != (Object)null
				select x;
		}

		/// <summary>
		/// Get all character objects currently selected in Studio's Workspace.
		/// </summary>
		public static IEnumerable<OCIChar> GetSelectedCharacters()
		{
			return GetSelectedObjects().OfType<OCIChar>();
		}

		/// <summary>
		/// Get all objects (all types) currently selected in Studio's Workspace.
		/// </summary>
		public static IEnumerable<ObjectCtrlInfo> GetSelectedObjects()
		{
			if (!StudioLoaded)
			{
				yield break;
			}
			TreeNodeObject[] selectNodes = Singleton<Studio>.Instance.treeNodeCtrl.selectNodes;
			for (int i = 0; i < selectNodes.Length; i++)
			{
				if (Singleton<Studio>.Instance.dicInfo.TryGetValue(selectNodes[i], out var value))
				{
					yield return value;
				}
			}
		}

		private static void CreateCategory(CurrentStateCategory category)
		{
			if (category == null)
			{
				throw new ArgumentNullException("category");
			}
			if ((Object)(object)_customStateRoot == (Object)null)
			{
				_customStateRoot = GameObject.Find("StudioScene/Canvas Main Menu/02_Manipulate/00_Chara/01_State/Viewport/Content");
			}
			category.CreateCategory(_customStateRoot);
		}

		internal static void Init(bool insideStudio)
		{
			InsideStudio = insideStudio;
			if (insideStudio)
			{
				Hooks.SetupHooks();
				StudioSaveLoadApi.Init();
				SceneManager.sceneLoaded += SceneLoaded;
			}
		}

		private static void SceneLoaded(Scene scene, LoadSceneMode loadSceneMode)
		{
			if (StudioLoaded || !(((Scene)(ref scene)).name == "Studio"))
			{
				return;
			}
			StudioLoaded = true;
			if (StudioAPI.StudioLoadedChanged != null)
			{
				Delegate[] invocationList = StudioAPI.StudioLoadedChanged.GetInvocationList();
				foreach (Delegate obj in invocationList)
				{
					try
					{
						((EventHandler)obj)(KoikatuAPI.Instance, EventArgs.Empty);
					}
					catch (Exception ex)
					{
						KoikatuAPI.Logger.LogError((object)ex);
					}
				}
			}
			((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(DelayedLoadCo());
			static IEnumerator DelayedLoadCo()
			{
				yield return null;
				foreach (CurrentStateCategory customCurrentStateCategory in _customCurrentStateCategories)
				{
					CreateCategory(customCurrentStateCategory);
				}
				yield return null;
				ToolbarManager.OnStudioLoaded();
			}
		}

		[Conditional("DEBUG")]
		private unsafe static void DebugControls()
		{
			CurrentStateCategory orCreateCurrentStateCategory = GetOrCreateCurrentStateCategory("Control test category");
			ObservableExtensions.Subscribe<int>((IObservable<int>)orCreateCurrentStateCategory.AddControl(new CurrentStateCategoryToggle("Test 1", 2, delegate(OCIChar c)
			{
				ManualLogSource logger = KoikatuAPI.Logger;
				object obj;
				if (c == null)
				{
					obj = null;
				}
				else
				{
					ChaControl charInfo = c.charInfo;
					obj = ((charInfo != null) ? ((Object)charInfo).name : null);
				}
				logger.LogMessage((object)((string)obj + " - updateValue"));
				return 1;
			})).Value, (Action<int>)delegate(int val)
			{
				KoikatuAPI.Logger.LogMessage((object)val);
			});
			ObservableExtensions.Subscribe<int>((IObservable<int>)orCreateCurrentStateCategory.AddControl(new CurrentStateCategoryToggle("Test 2", 3, (OCIChar c) => 2)).Value, (Action<int>)delegate(int val)
			{
				KoikatuAPI.Logger.LogMessage((object)val);
			});
			ObservableExtensions.Subscribe<int>((IObservable<int>)orCreateCurrentStateCategory.AddControl(new CurrentStateCategoryToggle("Test 3", 4, (OCIChar c) => 3)).Value, (Action<int>)delegate(int val)
			{
				KoikatuAPI.Logger.LogMessage((object)val);
			});
			CurrentStateCategory orCreateCurrentStateCategory2 = GetOrCreateCurrentStateCategory("Control test category");
			ObservableExtensions.Subscribe<bool>((IObservable<bool>)orCreateCurrentStateCategory2.AddControl(new CurrentStateCategorySwitch("Test add", (OCIChar c) => true)).Value, (Action<bool>)delegate(bool val)
			{
				KoikatuAPI.Logger.LogMessage((object)val);
			});
			ObservableExtensions.Subscribe<float>((IObservable<float>)orCreateCurrentStateCategory2.AddControl(new CurrentStateCategorySlider("Test slider", (OCIChar c) => 0.75f)).Value, (Action<float>)delegate(float val)
			{
				KoikatuAPI.Logger.LogMessage((object)val);
			});
			ObservableExtensions.Subscribe<int>((IObservable<int>)orCreateCurrentStateCategory2.AddControl(new CurrentStateCategoryDropdown("dropdown test", new string[3] { "item 1", "i2", "test 3" }, (OCIChar c) => 1)).Value, (Action<int>)delegate(int val)
			{
				KoikatuAPI.Logger.LogMessage((object)("dd " + val));
			});
			orCreateCurrentStateCategory2.AddControls(new CurrentStateCategoryColorPicker("Test Color Picker", (OCIChar c) => Color.white, delegate(Color c)
			{
				//IL_000a: Unknown result type (might be due to invalid IL or missing references)
				//IL_000b: Unknown result type (might be due to invalid IL or missing references)
				ManualLogSource logger = KoikatuAPI.Logger;
				Color val = c;
				logger.LogMessage((object)("color picker: " + ((object)(*(Color*)(&val))/*cast due to .constrained prefix*/).ToString()));
			}));
			ToolbarManager.AddLeftToolbarControl(new SimpleToolbarButton("test", "test text", () => new Texture2D(32, 32), (BaseUnityPlugin)(object)KoikatuAPI.Instance, delegate(InputButton btn)
			{
				Console.WriteLine("Toolbar button click " + ((object)(*(InputButton*)(&btn))/*cast due to .constrained prefix*/).ToString());
			}));
			ToolbarManager.AddLeftToolbarControl(new SimpleToolbarToggle("test toggle", "test toggle text", () => new Texture2D(55, 32), initialValue: true, (BaseUnityPlugin)(object)KoikatuAPI.Instance, delegate(bool v)
			{
				Console.WriteLine("Toolbar toggle change " + v);
			}));
		}
	}
	/// <summary>
	/// Useful extensions for studio metaobjects
	/// </summary>
	public static class StudioObjectExtensions
	{
		private static Studio Studio => Singleton<Studio>.Instance;

		/// <summary>
		/// Get the ObjectCtrlInfo object that uses this ObjectInfo.
		/// If the object was not found in current scene, null is returned.
		/// </summary>
		public static ObjectCtrlInfo GetObjectCtrlInfo(this ObjectInfo obj)
		{
			if (obj == null)
			{
				throw new ArgumentNullException("obj");
			}
			if ((Object)(object)Studio == (Object)null)
			{
				throw new InvalidOperationException("Studio is not initialized yet!");
			}
			return Studio.dicObjectCtrl.Values.FirstOrDefault((ObjectCtrlInfo x) => x.objectInfo == obj);
		}

		/// <summary>
		/// Get the ID of this object as used in the currently loaded scene.
		/// If the object was not found in current scene, -1 is returned.
		/// </summary>
		public static int GetSceneId(this ObjectCtrlInfo obj)
		{
			if (obj == null)
			{
				throw new ArgumentNullException("obj");
			}
			if ((Object)(object)Studio == (Object)null)
			{
				throw new InvalidOperationException("Studio is not initialized yet!");
			}
			if (Studio.dicObjectCtrl.TryGetValue(obj.objectInfo.dicKey, out var value) && value == obj)
			{
				return obj.objectInfo.dicKey;
			}
			return -1;
		}

		/// <summary>
		/// Get the ID of this object as used in the currently loaded scene.
		/// If the object was not found in current scene, -1 is returned.
		/// </summary>
		public static int GetSceneId(this ObjectInfo obj)
		{
			if (obj == null)
			{
				throw new ArgumentNullException("obj");
			}
			if ((Object)(object)Studio == (Object)null)
			{
				throw new InvalidOperationException("Studio is not initialized yet!");
			}
			if (Studio.dicObjectCtrl.TryGetValue(obj.dicKey, out var value) && value.objectInfo == obj)
			{
				return obj.dicKey;
			}
			return -1;
		}

		public static OCIChar GetOCIChar(this ChaControl chaControl)
		{
			if (!StudioAPI.InsideStudio)
			{
				return null;
			}
			Dictionary<TreeNodeObject, ObjectCtrlInfo> dicInfo = Singleton<Studio>.Instance.dicInfo;
			IEnumerable<OCIChar> source = dicInfo.Values.OfType<OCIChar>();
			return source.FirstOrDefault((OCIChar x) => (Object)(object)x.charInfo == (Object)(object)chaControl);
		}

		/// <summary>
		/// Get character component for this studio object
		/// </summary>
		public static ChaControl GetChaControl(this OCIChar ociChar)
		{
			return ociChar.charInfo;
		}

		/// <summary>
		/// Try to get the ObjectCtrlInfo controlled by this TreeNodeObject.
		/// </summary>
		public static bool TryGetObjectCtrlInfo(this TreeNodeObject tno, out ObjectCtrlInfo objectCtrlInfo)
		{
			return Studio.dicInfo.TryGetValue(tno, out objectCtrlInfo);
		}
	}
}
namespace KKAPI.Studio.UI
{
	/// <summary>
	/// Base class of controls that hold a value. 
	/// Subscribe to <see cref="P:KKAPI.Studio.UI.BaseCurrentStateEditableGuiEntry`1.Value" /> to update your control's state whenever the value changes.
	/// </summary>
	/// <typeparam name="T">Type of the held value</typeparam>
	public abstract class BaseCurrentStateEditableGuiEntry<T> : CurrentStateCategorySubItemBase
	{
		private readonly Func<OCIChar, T> _updateValue;

		/// <summary>
		/// Current value of this control
		/// </summary>
		public BehaviorSubject<T> Value { get; }

		/// <summary>
		/// Create a new control that holds a value
		/// </summary>
		/// <param name="name">Name of the control</param>
		/// <param name="updateValue">Function called every time current character changes and the value needs to be updated</param>
		/// <param name="initialValue">Initial value used before first updateValue call</param>
		protected BaseCurrentStateEditableGuiEntry(string name, Func<OCIChar, T> updateValue, T initialValue = default(T))
			: base(name)
		{
			_updateValue = updateValue ?? throw new ArgumentNullException("updateValue");
			Value = new BehaviorSubject<T>(initialValue);
		}

		/// <inheritdoc />
		protected internal override void OnUpdateInfo(OCIChar ociChar)
		{
			Value.OnNext(_updateValue(ociChar));
		}
	}
	/// <summary>
	/// Category under the Anim &gt; CustomState tab
	/// </summary>
	public class CurrentStateCategory
	{
		private static GameObject _originalText;

		private readonly List<CurrentStateCategorySubItemBase> _subItems;

		private GameObject _categoryContentsObject;

		/// <summary>
		/// Name of the category. Controls are drawn under it.
		/// </summary>
		public string CategoryName { get; }

		/// <summary>
		/// All custom controls under this category.
		/// </summary>
		public IEnumerable<CurrentStateCategorySubItemBase> SubItems => _subItems;

		/// <summary>
		/// The category was created and still exists.
		/// </summary>
		public bool Created => (Object)(object)_categoryContentsObject != (Object)null;

		/// <summary>
		/// Create a new custom CurrentState category
		/// </summary>
		/// <param name="categoryName">Name of the category</param>
		/// <param name="subItems">Controls under this category</param>
		[Obsolete("Manually creating categories is no longer supported", true)]
		public CurrentStateCategory(string categoryName, IEnumerable<CurrentStateCategorySubItemBase> subItems)
		{
			CategoryName = categoryName;
			_subItems = subItems.ToList();
		}

		/// <summary>
		/// Create a new custom CurrentState category
		/// </summary>
		internal CurrentStateCategory(string categoryName)
		{
			CategoryName = categoryName;
			_subItems = new List<CurrentStateCategorySubItemBase>();
		}

		/// <summary>
		/// Used by the API to actually create the custom control object
		/// </summary>
		protected internal virtual void CreateCategory(GameObject containerObject)
		{
			//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
			//IL_00be: Expected O, but got Unknown
			//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
			//IL_0111: Unknown result type (might be due to invalid IL or missing references)
			//IL_011b: Expected O, but got Unknown
			if ((Object)(object)containerObject == (Object)null)
			{
				throw new ArgumentNullException("containerObject");
			}
			if (!StudioAPI.StudioLoaded)
			{
				throw new InvalidOperationException("Called before studio was loaded");
			}
			if (!Created)
			{
				if ((Object)(object)_originalText == (Object)null)
				{
					_originalText = GameObject.Find("StudioScene/Canvas Main Menu/02_Manipulate/00_Chara/01_State/Viewport/Content/Cos/Text (TMP)");
				}
				GameObject val = Object.Instantiate<GameObject>(_originalText, containerObject.transform, true);
				val.AddComponent<LayoutElement>();
				((Object)val).name = CategoryName + "_Header_SAPI";
				TextMeshProUGUI component = val.GetComponent<TextMeshProUGUI>();
				((TMP_Text)component).fontSize = 15f;
				((TMP_Text)component).fontSizeMax = 15f;
				((TMP_Text)component).text = CategoryName;
				_categoryContentsObject = new GameObject(CategoryName + "_Items_SAPI");
				_categoryContentsObject.transform.SetParent(containerObject.transform);
				RectTransform val2 = _categoryContentsObject.AddComponent<RectTransform>();
				val2.pivot = new Vector2(0f, 0.5f);
				((Transform)val2).localScale = Vector3.one;
				VerticalLayoutGroup val3 = _categoryContentsObject.AddComponent<VerticalLayoutGroup>();
				((LayoutGroup)val3).padding = new RectOffset(0, 0, 0, 0);
				((HorizontalOrVerticalLayoutGroup)val3).spacing = 4f;
				((LayoutGroup)val3).childAlignment = (TextAnchor)0;
				CreateControls(SubItems);
			}
		}

		/// <summary>
		/// Fired when currently selected character changes and the controls need to be updated
		/// </summary>
		/// <param name="ociChar">Newly selected character</param>
		protected internal virtual void UpdateInfo(OCIChar ociChar)
		{
			foreach (CurrentStateCategorySubItemBase subItem in SubItems)
			{
				subItem.OnUpdateInfo(ociChar);
			}
		}

		/// <summary>
		/// Add new control to this category
		/// </summary>
		public T AddControl<T>(T control) where T : CurrentStateCategorySubItemBase
		{
			_subItems.Add(control);
			if (StudioAPI.StudioLoaded)
			{
				CreateControls(new CurrentStateCategorySubItemBase[1] { control });
			}
			return control;
		}

		/// <summary>
		/// Add new controls to this category
		/// </summary>
		public void AddControls(params CurrentStateCategorySubItemBase[] controls)
		{
			_subItems.AddRange(controls);
			if (StudioAPI.StudioLoaded)
			{
				CreateControls(controls);
			}
		}

		private void CreateControls(IEnumerable<CurrentStateCategorySubItemBase> controls)
		{
			foreach (CurrentStateCategorySubItemBase control in controls)
			{
				control.CreateItemInt(_categoryContentsObject);
			}
		}
	}
	/// <summary>
	/// Custom control that draws a color picker in the Chara &gt; CurrentState studio menu.
	/// </summary>
	public class CurrentStateCategoryColorPicker : BaseCurrentStateEditableGuiEntry<Color>
	{
		private static GameObject _originalObject;

		private const float LineSpacing = 0.5f;

		private readonly Action<Color> OnValueChanged;

		/// <summary>
		/// Custom control that draws a color picker in the Chara &gt; CurrentState studio menu.
		/// </summary>
		/// <param name="name">Name of the color picker, shown on left</param> 
		/// <param name="updateValue">Function called when the current character changes and the slider value needs to be updated.</param>
		/// <param name="onValueChanged">Action to perform when changing the color in the color picker</param>
		public CurrentStateCategoryColorPicker(string name, Func<OCIChar, Color> updateValue, Action<Color> onValueChanged)
			: base(name, updateValue, default(Color))
		{
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			OnValueChanged = onValueChanged;
		}

		/// <inheritdoc />
		protected override GameObject CreateItem(GameObject categoryObject)
		{
			//IL_005e: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
			//IL_010e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0118: Expected O, but got Unknown
			//IL_0125: Unknown result type (might be due to invalid IL or missing references)
			//IL_012f: Expected O, but got Unknown
			if ((Object)(object)_originalObject == (Object)null)
			{
				_originalObject = GameObject.Find("StudioScene/Canvas Main Menu/02_Manipulate/00_Chara/01_State/Viewport/Content/Etc/Color");
			}
			GameObject val = Object.Instantiate<GameObject>(_originalObject, categoryObject.transform, true);
			val.SetActive(true);
			((Object)val).name = "CustomColor " + base.Name;
			val.transform.localScale = Vector3.one;
			Text componentInChildren = val.GetComponentInChildren<Text>(true);
			componentInChildren.lineSpacing = 0.5f;
			((Component)componentInChildren).gameObject.SetActive(true);
			((Object)((Component)componentInChildren).gameObject).name = "Text " + base.Name;
			componentInChildren.text = base.Name;
			Button componentInChildren2 = val.GetComponentInChildren<Button>(true);
			((Component)componentInChildren2).gameObject.SetActive(true);
			Image image = ((Component)componentInChildren2).GetComponentInChildren<Image>(true);
			((Component)image).gameObject.SetActive(true);
			((Graphic)image).color = base.Value.Value;
			((UnityEventBase)(object)componentInChildren2.onClick).ActuallyRemoveAllListeners();
			((UnityEvent)componentInChildren2.onClick).AddListener((UnityAction)delegate
			{
				//IL_0016: Unknown result type (might be due to invalid IL or missing references)
				base.Value.OnNext(base.Value.Value);
			});
			((UnityEvent)componentInChildren2.onClick).AddListener((UnityAction)delegate
			{
				//IL_0020: Unknown result type (might be due to invalid IL or missing references)
				Singleton<Studio>.Instance.colorPalette.Setup(base.Name, base.Value.Value, (Action<Color>)delegate(Color c)
				{
					//IL_000b: Unknown result type (might be due to invalid IL or missing references)
					//IL_0017: Unknown result type (might be due to invalid IL or missing references)
					OnValueChanged(c);
					((Graphic)image).color = c;
				}, true);
				Singleton<Studio>.Instance.colorPalette.visible = true;
			});
			ObservableExtensions.Subscribe<Color>((IObservable<Color>)base.Value, (Action<Color>)delegate(Color newValue)
			{
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				((Graphic)image).color = newValue;
			});
			return val;
		}
	}
	/// <summary>
	/// Custom control that draws a dropdown menu in the Chara &gt; CurrentState studio menu.
	/// </summary>
	public class CurrentStateCategoryDropdown : BaseCurrentStateEditableGuiEntry<int>
	{
		private readonly string[] _items;

		private static GameObject _originalObject;

		private const string ObjectSourcePath = "StudioScene/Canvas Main Menu/02_Manipulate/00_Chara/02_Kinematic/05_Etc/Eyes Draw";

		/// <summary>
		/// A dropdown for the Chara &gt; CurrentState studio menu.
		/// </summary>
		/// <param name="name">Name of the button, shown on left.</param>
		/// <param name="items">Items shown in the dropdown box. Value is the currently selected index.</param>
		/// <param name="updateValue">Function called when the current character changes and the on/off state needs to be updated.
		/// <code>OCIChar</code> is the newly selected character. Return the new state. Can't be null.</param>
		public CurrentStateCategoryDropdown(string name, string[] items, Func<OCIChar, int> updateValue)
			: base(name, updateValue, 0)
		{
			_items = items;
		}

		/// <inheritdoc />
		protected override GameObject CreateItem(GameObject categoryObject)
		{
			//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
			//IL_0139: Unknown result type (might be due to invalid IL or missing references)
			//IL_014f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0190: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)_originalObject == (Object)null)
			{
				_originalObject = GameObject.Find("StudioScene/Canvas Main Menu/02_Manipulate/00_Chara/02_Kinematic/05_Etc/Eyes Draw");
				foreach (Transform item in from Transform t in (IEnumerable)_originalObject.transform
					where ((Object)t).name.StartsWith("Toggle")
					select t)
				{
					Object.DestroyImmediate((Object)(object)((Component)item).gameObject);
				}
			}
			GameObject val = Object.Instantiate<GameObject>(_originalObject, categoryObject.transform, true);
			val.gameObject.SetActive(true);
			val.transform.localScale = Vector3.one;
			((Object)val).name = "CustomDropdown " + base.Name;
			LayoutElement val2 = val.AddComponent<LayoutElement>();
			val2.preferredHeight = 20f;
			val2.preferredWidth = 210f;
			TextMeshProUGUI componentInChildren = ((Component)val.transform.Find("TextMeshPro")).GetComponentInChildren<TextMeshProUGUI>(true);
			((TMP_Text)componentInChildren).lineSpacing = -20f;
			((Component)componentInChildren).gameObject.SetActive(true);
			((TMP_Text)componentInChildren).text = base.Name;
			RectTransform rectTransform = ((TMP_Text)componentInChildren).rectTransform;
			rectTransform.offsetMin = new Vector2(0f, -20f);
			rectTransform.offsetMax = new Vector2(100f, 0f);
			Dropdown dropdown = val.GetComponentInChildren<Dropdown>(true);
			((Component)dropdown).gameObject.SetActive(true);
			RectTransform component = ((Component)dropdown).GetComponent<RectTransform>();
			component.offsetMin = new Vector2(100f, -20f);
			component.offsetMax = new Vector2(210f, 0f);
			dropdown.ClearOptions();
			dropdown.AddOptions(_items.ToList());
			((UnityEventBase)(object)dropdown.onValueChanged).ActuallyRemoveAllListeners();
			DropdownEvent onValueChanged = dropdown.onValueChanged;
			BehaviorSubject<int> value = base.Value;
			((UnityEvent<int>)(object)onValueChanged).AddListener((UnityAction<int>)value.OnNext);
			ObservableExtensions.Subscribe<int>((IObservable<int>)base.Value, (Action<int>)delegate(int newSet)
			{
				dropdown.value = newSet;
			});
			return val;
		}
	}
	/// <summary>
	/// Custom control that draws a slider in the Chara &gt; CurrentState studio menu.
	/// </summary>
	public class CurrentStateCategorySlider : BaseCurrentStateEditableGuiEntry<float>
	{
		private static GameObject _originalObject;

		private const float LineSpacing = 0.5f;

		/// <summary>
		/// Minimum value of the slider
		/// </summary>
		public float MinValue { get; }

		/// <summary>
		/// Maximum value of the slider
		/// </summary>
		public float MaxValue { get; }

		/// <summary>
		/// Custom control that draws a slider in the Chara &gt; CurrentState studio menu.
		/// </summary>
		/// <param name="name">Name of the button, shown on left</param> 
		/// <param name="updateValue">Function called when the current character changes and the slider value needs to be updated.
		/// <code>OCIChar</code> is the newly selected character. Return the new state. Can't be null.</param>
		/// <param name="minValue">Minimum value of the slider</param>
		/// <param name="maxValue">Maximum value of the slider</param>
		public CurrentStateCategorySlider(string name, Func<OCIChar, float> updateValue, float minValue = 0f, float maxValue = 1f)
			: base(name, updateValue, 0f)
		{
			if (minValue >= maxValue)
			{
				throw new ArgumentException("minValue has to be smaller than maxValue");
			}
			MinValue = minValue;
			MaxValue = maxValue;
		}

		/// <inheritdoc />
		protected override GameObject CreateItem(GameObject categoryObject)
		{
			//IL_005c: Unknown result type (might be due to invalid IL or missing references)
			//IL_00be: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)_originalObject == (Object)null)
			{
				_originalObject = GameObject.Find("StudioScene/Canvas Main Menu/02_Manipulate/00_Chara/01_State/Viewport/Content/Etc/Cheek");
			}
			GameObject val = Object.Instantiate<GameObject>(_originalObject, categoryObject.transform, true);
			val.gameObject.SetActive(true);
			((Object)val).name = "CustomSlider " + base.Name;
			val.transform.localScale = Vector3.one;
			Text componentInChildren = val.GetComponentInChildren<Text>(true);
			componentInChildren.lineSpacing = 0.5f;
			((Component)componentInChildren).gameObject.SetActive(true);
			((Object)((Component)componentInChildren).gameObject).name = "Text " + base.Name;
			componentInChildren.text = base.Name;
			RectTransform rectTransform = ((Graphic)componentInChildren).rectTransform;
			rectTransform.offsetMin = new Vector2(0f, -20f);
			rectTransform.offsetMax = new Vector2(100f, 0f);
			Slider slider = val.GetComponentInChildren<Slider>(true);
			((Component)slider).gameObject.SetActive(true);
			((Object)((Component)slider).gameObject).name = "Slider " + base.Name;
			slider.minValue = MinValue;
			slider.maxValue = MaxValue;
			slider.value = base.Value.Value;
			((UnityEventBase)slider.onValueChanged).RemoveAllListeners();
			SliderEvent onValueChanged = slider.onValueChanged;
			BehaviorSubject<float> value = base.Value;
			((UnityEvent<float>)(object)onValueChanged).AddListener((UnityAction<float>)value.OnNext);
			ObservableExtensions.Subscribe<float>((IObservable<float>)base.Value, (Action<float>)delegate(float newValue)
			{
				slider.value = newValue;
			});
			return val;
		}
	}
	/// <summary>
	/// Base of custom controls created under CurrentState category
	/// </summary>
	public abstract class CurrentStateCategorySubItemBase
	{
		/// <summary>
		/// Name of the setting, displayed to the left
		/// </summary>
		public string Name { get; }

		/// <summary>
		/// The control's root gameobject. null if the control was not created yet.
		/// </summary>
		public GameObject RootGameObject { get; private set; }

		/// <summary>
		/// The control was created and still exists.
		/// </summary>
		public bool Created => (Object)(object)RootGameObject != (Object)null;

		/// <summary>
		/// The control is visible to the user (usually the same as it's GameObject being active).
		/// </summary>
		public BehaviorSubject<bool> Visible { get; }

		/// <summary>
		/// Create a new custom CurrentState control
		/// </summary>
		/// <param name="name">Name of the setting displayed on the left</param>
		protected CurrentStateCategorySubItemBase(string name)
		{
			Name = name ?? throw new ArgumentNullException("name");
			Visible = new BehaviorSubject<bool>(true);
			ObservableExtensions.Subscribe<bool>((IObservable<bool>)Visible, (Action<bool>)delegate(bool b)
			{
				if ((Object)(object)RootGameObject != (Object)null)
				{
					RootGameObject.SetActive(b);
				}
			});
		}

		/// <summary>
		/// Fired when API wants to create the control. Should return the control's root GameObject
		/// </summary>
		/// <param name="categoryObject">Parent object of the control to be created</param>
		protected abstract GameObject CreateItem(GameObject categoryObject);

		internal void CreateItemInt(GameObject categoryObject)
		{
			if ((Object)(object)categoryObject == (Object)null)
			{
				throw new ArgumentNullException("categoryObject");
			}
			if (!StudioAPI.StudioLoaded)
			{
				throw new InvalidOperationException("Called before studio was loaded");
			}
			if (!Created)
			{
				GameObject val = CreateItem(categoryObject);
				if ((Object)(object)val == (Object)null)
				{
					throw new ArgumentException("CreateItem has to return a GameObject, check its overload in " + GetType().FullName);
				}
				RootGameObject = val;
				val.SetActive(Visible.Value);
			}
		}

		/// <summary>
		/// Fired when currently selected character changes and the control need to be updated
		/// </summary>
		/// <param name="ociChar">Newly selected character</param>
		protected internal abstract void OnUpdateInfo(OCIChar ociChar);
	}
	/// <summary>
	/// Custom control that draws from 2 to 4 radio buttons (they are drawn like toggles)
	/// </summary>
	public class CurrentStateCategoryToggle : BaseCurrentStateEditableGuiEntry<int>
	{
		private static GameObject _originalToggle;

		private const float LineSpacing = 0.5f;

		/// <summary>
		/// Number of the radio buttons, can be 2, 3 or 4
		/// </summary>
		public int ToggleCount { get; }

		/// <summary>
		/// Currently selected button (starts at 0)
		/// </summary>
		[Obsolete("Use Value instead")]
		public BehaviorSubject<int> SelectedIndex => base.Value;

		/// <summary>
		/// A toggle list for the Chara &gt; CurrentState studio menu.
		/// </summary>
		/// <param name="name">Name of the list, shown on left</param>
		/// <param name="toggleCount">Number of the toggles, can be 2, 3 or 4</param>
		/// <param name="onUpdateSelection">Function called when the current character changes and the selected index needs to be updated.
		/// <code>OCIChar</code> is the newly selected character. Return the new selected index. Can't be null.</param>
		public CurrentStateCategoryToggle(string name, int toggleCount, Func<OCIChar, int> onUpdateSelection)
			: base(name, onUpdateSelection, 0)
		{
			if (toggleCount > 4 || toggleCount < 2)
			{
				throw new ArgumentException("Need to set 2 to 4 toggle buttons", "toggleCount");
			}
			ToggleCount = toggleCount;
		}

		/// <inheritdoc />
		protected override GameObject CreateItem(GameObject categoryObject)
		{
			//IL_0057: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
			//IL_0113: Unknown result type (might be due to invalid IL or missing references)
			//IL_0206: Unknown result type (might be due to invalid IL or missing references)
			//IL_021c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0232: Unknown result type (might be due to invalid IL or missing references)
			//IL_0237: Unknown result type (might be due to invalid IL or missing references)
			//IL_023c: Unknown result type (might be due to invalid IL or missing references)
			//IL_02ce: Unknown result type (might be due to invalid IL or missing references)
			//IL_02d8: Expected O, but got Unknown
			//IL_02e6: Unknown result type (might be due to invalid IL or missing references)
			//IL_02fa: Unknown result type (might be due to invalid IL or missing references)
			//IL_030b: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)_originalToggle == (Object)null)
			{
				_originalToggle = GameObject.Find("StudioScene/Canvas Main Menu/02_Manipulate/00_Chara/01_State/Viewport/Content/Etc/Tears");
			}
			GameObject val = Object.Instantiate<GameObject>(_originalToggle, categoryObject.transform, true);
			((Object)val).name = "CustomToggle-" + base.Name;
			val.transform.localScale = Vector3.one;
			List<Transform> list = TransformExtensions.Children(val.transform);
			foreach (Transform item in list.Skip(1))
			{
				Object.Destroy((Object)(object)((Component)item).gameObject);
			}
			Transform val2 = list[0];
			Text component = ((Component)val2).GetComponent<Text>();
			component.lineSpacing = 0.5f;
			((Object)val2).name = "Text " + base.Name;
			component.text = base.Name;
			RectTransform rectTransform = ((Graphic)component).rectTransform;
			rectTransform.offsetMin = new Vector2(0f, -20f);
			rectTransform.offsetMax = new Vector2(100f, 0f);
			List<Button> copiedToggles = new List<Button>(ToggleCount);
			GameObject val3 = GameObject.Find("StudioScene/Canvas Main Menu/02_Manipulate/00_Chara/01_State/Viewport/Content/Liquid");
			List<Transform> list2 = TransformExtensions.Children(val3.transform).Skip(1).Take(3)
				.ToList();
			foreach (Transform item2 in list2)
			{
				if (ToggleCount <= copiedToggles.Count)
				{
					break;
				}
				Transform val4 = Object.Instantiate<Transform>(item2, val.transform, true);
				Button component2 = ((Component)val4).GetComponent<Button>();
				((UnityEventBase)(object)component2.onClick).ActuallyRemoveAllListeners();
				copiedToggles.Add(component2);
				if (copiedToggles.Count == 3 && ToggleCount == 4)
				{
					val4 = Object.Instantiate<Transform>(item2, val.transform, true);
					component2 = ((Component)val4).GetComponent<Button>();
					((UnityEventBase)(object)component2.onClick).ActuallyRemoveAllListeners();
					copiedToggles.Add(component2);
					Transform obj = val4;
					obj.localPosition += ((Component)copiedToggles[1]).transform.localPosition - ((Component)copiedToggles[0]).transform.localPosition;
				}
			}
			for (int i = 0; i < copiedToggles.Count; i++)
			{
				Button val5 = copiedToggles[i];
				int buttonIndex = i;
				((Object)((Component)val5).transform).name = $"Button {base.Name} {buttonIndex}";
				((UnityEvent)val5.onClick).AddListener((UnityAction)delegate
				{
					base.Value.OnNext(buttonIndex);
				});
				((Component)val5).transform.localPosition = new Vector3(((Component)val5).transform.localPosition.x, 0f, 0f);
				((Component)val5).transform.localScale = Vector3.one;
				((Component)val5).gameObject.SetActive(true);
			}
			ObservableExtensions.Subscribe<int>((IObservable<int>)base.Value, (Action<int>)delegate(int newval)
			{
				//IL_0033: Unknown result type (might be due to invalid IL or missing references)
				//IL_002c: Unknown result type (might be due to invalid IL or missing references)
				for (int j = 0; j < copiedToggles.Count; j++)
				{
					Button val6 = copiedToggles[j];
					if (!((Object)(object)val6 == (Object)null))
					{
						((Graphic)((Selectable)val6).image).color = ((!((Selectable)val6).interactable || j != newval) ? Color.white : Color.green);
					}
				}
			});
			return val;
		}
	}
	/// <summary>
	/// Custom control that draws a single, circular button with an on/off state in the Chara &gt; CurrentState studio menu.
	/// </summary>
	public class CurrentStateCategorySwitch : BaseCurrentStateEditableGuiEntry<bool>
	{
		private static GameObject _originalObject;

		private const float LineSpacing = 0.5f;

		/// <summary>
		/// A single button for the Chara &gt; CurrentState studio menu.
		/// </summary>
		/// <param name="name">Name of the button, shown on left</param> 
		/// <param name="updateValue">Function called when the current character changes and the on/off state needs to be updated.
		/// <code>OCIChar</code> is the newly selected character. Return the new state. Can't be null.</param>
		public CurrentStateCategorySwitch(string name, Func<OCIChar, bool> updateValue)
			: base(name, updateValue, false)
		{
		}

		/// <inheritdoc />
		protected override GameObject CreateItem(GameObject categoryObject)
		{
			//IL_0046: Unknown result type (might be due to invalid IL or missing references)
			//IL_00be: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)_originalObject == (Object)null)
			{
				_originalObject = GameObject.Find("StudioScene/Canvas Main Menu/02_Manipulate/00_Chara/01_State/Viewport/Content/Etc/Son");
			}
			GameObject val = Object.Instantiate<GameObject>(_originalObject, categoryObject.transform, true);
			val.gameObject.SetActive(true);
			val.transform.localScale = Vector3.one;
			((Object)val).name = "CustomSwitch " + base.Name;
			Text componentInChildren = val.GetComponentInChildren<Text>(true);
			componentInChildren.lineSpacing = 0.5f;
			((Component)componentInChildren).gameObject.SetActive(true);
			((Object)((Component)componentInChildren).gameObject).name = "Text " + base.Name;
			componentInChildren.text = base.Name;
			RectTransform rectTransform = ((Graphic)componentInChildren).rectTransform;
			rectTransform.offsetMin = new Vector2(0f, -20f);
			rectTransform.offsetMax = new Vector2(100f, 0f);
			Toggle toggle = val.GetComponentInChildren<Toggle>(true);
			((Component)toggle).gameObject.SetActive(true);
			((Object)((Component)toggle).gameObject).name = "Button " + base.Name;
			toggle.isOn = base.Value.Value;
			((UnityEventBase)toggle.onValueChanged).RemoveAllListeners();
			ToggleEvent onValueChanged = toggle.onValueChanged;
			BehaviorSubject<bool> value = base.Value;
			((UnityEvent<bool>)(object)onValueChanged).AddListener((UnityAction<bool>)value.OnNext);
			ObservableExtensions.Subscribe<bool>((IObservable<bool>)base.Value, (Action<bool>)delegate(bool newSet)
			{
				toggle.isOn = newSet;
			});
			return val;
		}
	}
	/// <summary>
	/// A container for the value of a ColorPicker, associated label and button, and the setter method that triggers on value change.
	/// </summary>
	public class SceneEffectsColorPickerSet
	{
		private Color CurrentValue;

		private string _text;

		/// <summary>
		/// Label UI element.
		/// </summary>
		public TextMeshProUGUI Label { get; set; }

		/// <summary>
		/// Button UI element.
		/// </summary>
		public Button Button { get; set; }

		/// <summary>
		/// Color image, actual click functionality handled by button.
		/// </summary>
		public Image ColorImage { get; set; }

		/// <summary>
		/// Method called when the value of the Color is changed.
		/// </summary>
		public Action<Color> Setter { get; set; }

		/// <summary>
		/// Get or set the text of the label.
		/// </summary>
		public string Text
		{
			get
			{
				return _text;
			}
			set
			{
				_text = value;
				((TMP_Text)Label).text = value;
			}
		}

		/// <summary>
		/// Get or set the value of the ColorPicker.
		/// </summary>
		public Color Value
		{
			get
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				return GetValue();
			}
			set
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				SetValue(value);
			}
		}

		/// <summary>
		/// Create a new ColorPicker. Typically, you want to use SceneEffectsCategory.AddColorPicker instead of creating these manually.
		/// </summary>
		/// <param name="label">Label UI element</param>
		/// <param name="button">Button component</param>
		/// <param name="text">Label text</param>
		/// <param name="setter">Method that will be called on value change</param>
		/// <param name="initialValue">The initial value to show on the ColorPicker.</param>
		public SceneEffectsColorPickerSet(TextMeshProUGUI label, Button button, string text, Action<Color> setter, Color initialValue)
		{
			//IL_0035: Unknown result type (might be due to invalid IL or missing references)
			//IL_003d: Unknown result type (might be due to invalid IL or missing references)
			//IL_003f: Unknown result type (might be due to invalid IL or missing references)
			//IL_005c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0066: Expected O, but got Unknown
			Label = label;
			Button = button;
			ColorImage = ((Component)button).GetComponent<Image>();
			Setter = setter;
			Text = text;
			((Graphic)ColorImage).color = initialValue;
			CurrentValue = initialValue;
			((UnityEventBase)button.onClick).RemoveAllListeners();
			((UnityEvent)button.onClick).AddListener((UnityAction)delegate
			{
				//IL_0011: Unknown result type (might be due to invalid IL or missing references)
				Singleton<Studio>.Instance.colorPalette.Setup(Text, Value, (Action<Color>)SetValue, true);
				Singleton<Studio>.Instance.colorPalette.visible = true;
			});
			((Object)((Component)Label).gameObject).name = "Label " + Text;
			((Object)((Component)Button).gameObject).name = "ColorPicker " + Text;
		}

		/// <summary>
		/// Get the value of the ColorPicker.
		/// </summary>
		/// <returns>Value of the ColorPicker</returns>
		public Color GetValue()
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return CurrentValue;
		}

		/// <summary>
		/// Set the value of the ColorPicker and trigger the Setter method.
		/// </summary>
		/// <param name="value">Value to set the ColorPicker</param>
		public void SetValue(Color value)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			SetValue(value, triggerEvents: true);
		}

		/// <summary>
		/// Set the value of the
		/// </summary>
		/// <param name="value">Value to set the ColorPicker</param>
		/// <param name="triggerEvents">Whether to trigger the Setter method</param>
		public void SetValue(Color value, bool triggerEvents)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			CurrentValue = value;
			((Graphic)ColorImage).color = value;
			if (triggerEvents)
			{
				Setter(value);
			}
		}
	}
	/// <summary>
	/// A container for the value of a ColorPicker, associated label and button, and the setter method that triggers on value change.
	/// </summary>
	public class SceneEffectsLabelSet
	{
		/// <summary>
		/// Label UI element.
		/// </summary>
		public TextMeshProUGUI Label { get; set; }

		/// <summary>
		/// Get or set the text of the label.
		/// </summary>
		public string Text
		{
			get
			{
				return ((TMP_Text)Label).text;
			}
			set
			{
				((TMP_Text)Label).text = value;
			}
		}

		/// <summary>
		/// Create a new Label. Typically, you want to use SceneEffectsCategory.AddLabel instead of creating these manually.
		/// </summary>
		/// <param name="label">Label UI element</param>
		/// <param name="text">Label text</param>
		public SceneEffectsLabelSet(TextMeshProUGUI label, string text)
		{
			Label = label;
			Text = text;
			((Object)((Component)Label).gameObject).name = "Label " + Text;
		}
	}
	/// <summary>
	/// A container for the value of a toggle, associated label and toggle UI elements, and the setter method that triggers on value change.
	/// </summary>
	public class SceneEffectsToggleSet
	{
		private bool CurrentValue;

		private bool EventsEnabled = true;

		private string _text;

		/// <summary>
		/// Label UI element.
		/// </summary>
		public TextMeshProUGUI Label { get; set; }

		/// <summary>
		/// Toggle UI element.
		/// </summary>
		public Toggle Toggle { get; set; }

		/// <summary>
		/// Method called when the value of the toggle is changed.
		/// </summary>
		public Action<bool> Setter { get; set; }

		/// <summary>
		/// Initial state of the toggle.
		/// </summary>
		public bool InitialValue { get; set; }

		/// <summary>
		/// Get or set the text of the label.
		/// </summary>
		public string Text
		{
			get
			{
				return _text;
			}
			set
			{
				_text = value;
				((TMP_Text)Label).text = value;
			}
		}

		/// <summary>
		/// Get or set the value of the toggle.
		/// </summary>
		public bool Value
		{
			get
			{
				return GetValue();
			}
			set
			{
				SetValue(value);
			}
		}

		/// <summary>
		/// Create a new ToggleSet. Typically you want to use SceneEffectsCategory.AddToggleSet instead of creating these manually.
		/// </summary>
		/// <param name="label">Label UI element</param>
		/// <param name="toggle">Toggle UI element</param>
		/// <param name="text">Label text</param>
		/// <param name="setter">Method that will be called on value change</param>
		/// <param name="initialValue">Initial state of the toggle</param>
		public SceneEffectsToggleSet(TextMeshProUGUI label, Toggle toggle, string text, Action<bool> setter, bool initialValue)
		{
			Label = label;
			Toggle = toggle;
			Setter = setter;
			InitialValue = initialValue;
			Value = InitialValue;
			Text = text;
			Toggle.isOn = Value;
			((UnityEventBase)Toggle.onValueChanged).RemoveAllListeners();
			((UnityEvent<bool>)(object)Toggle.onValueChanged).AddListener((UnityAction<bool>)delegate(bool value)
			{
				if (EventsEnabled)
				{
					Value = value;
				}
			});
			((Object)((Component)Label).gameObject).name = "Label " + Text;
			((Object)((Component)Toggle).gameObject).name = "Toggle " + Text;
		}

		/// <summary>
		/// Get the value of the toggle.
		/// </summary>
		/// <returns>Value of the toggle</returns>
		public bool GetValue()
		{
			return CurrentValue;
		}

		/// <summary>
		/// Set the value of the toggle and trigger the Setter method.
		/// </summary>
		/// <param name="value">Value to set the toggle</param>
		public void SetValue(bool value)
		{
			SetValue(value, triggerEvents: true);
		}

		/// <summary>
		/// Set the value of the toggle.
		/// </summary>
		/// <param name="value">Value to set the toggle</param>
		/// <param name="triggerEvents">Whether to trigger the Setter method</param>
		public void SetValue(bool value, bool triggerEvents)
		{
			EventsEnabled = false;
			CurrentValue = value;
			Toggle.isOn = value;
			EventsEnabled = true;
			if (triggerEvents)
			{
				Setter(value);
			}
		}

		/// <summary>
		/// Reset the toggle to the initial value and trigger the Setter method.
		/// </summary>
		public void Reset()
		{
			Reset(triggerEvents: true);
		}

		/// <summary>
		/// Reset the toggle to the initial value.
		/// </summary>
		/// <param name="triggerEvents">Whether to trigger the Setter method</param>
		public void Reset(bool triggerEvents)
		{
			EventsEnabled = false;
			CurrentValue = InitialValue;
			Toggle.isOn = InitialValue;
			EventsEnabled = true;
			if (triggerEvents)
			{
				Setter(InitialValue);
			}
		}
	}
	/// <summary>
	/// Class that adds a new subcategory to the Scene Effects menu. Create a new instance and then add SliderSets, ToggleSets, DropdownSets, ColorPickerSets, or just plain LabelSets.
	/// </summary>
	public class SceneEffectsCategory
	{
		private const float OffsetMultiplier = -25f;

		private static bool _wasInitialized;

		private static GameObject _headerSource;

		private static GameObject _contentSource;

		private static GameObject _labelSource;

		private static GameObject _toggleSource;

		private static GameObject _sliderSource;

		private static GameObject _dropdownSource;

		private static GameObject _colorPickerSource;

		private static GameObject _inputSource;

		private static GameObject _buttonSource;

		private static Sprite _expandSprite;

		private static Sprite _collapseSprite;

		/// <summary>
		/// Labels that have been added.
		/// </summary>
		public List<SceneEffectsLabelSet> Labels = new List<SceneEffectsLabelSet>();

		/// <summary>
		/// Toggles that have been added.
		/// </summary>
		public List<SceneEffectsToggleSet> Toggles = new List<SceneEffectsToggleSet>();

		/// <summary>
		/// Sliders that have been added.
		/// </summary>
		public List<SceneEffectsSliderSet> Sliders = new List<SceneEffectsSliderSet>();

		/// <summary>
		/// Dropdowns that have been added.
		/// </summary>
		public List<SceneEffectsDropdownSet> Dropdowns = new List<SceneEffectsDropdownSet>();

		/// <summary>
		/// Color pickers that have been added.
		/// </summary>
		public List<SceneEffectsColorPickerSet> ColorPickers = new List<SceneEffectsColorPickerSet>();

		/// <summary>
		/// Element that contains the header of the category.
		/// </summary>
		public GameObject Header { get; set; }

		/// <summary>
		/// Element that contains the content of the category.
		/// </summary>
		public GameObject Content { get; set; }

		private static void Initialize()
		{
			if (!_wasInitialized)
			{
				SystemButtonCtrl systemButtonCtrl = Singleton<Studio>.Instance.systemButtonCtrl;
				GameObject val = TransformFindEx.FindLoop(((Component)systemButtonCtrl).transform, "01_Screen Effect");
				Transform obj = val.transform.Find("Screen Effect/Viewport/Content/Image Depth of Field");
				_headerSource = ((obj != null) ? ((Component)obj).gameObject : null) ?? throw new ArgumentException("Could not find Screen Effect/Viewport/Content/Image Depth of Field");
				Transform obj2 = val.transform.Find("Screen Effect/Viewport/Content/Depth of Field");
				_contentSource = ((obj2 != null) ? ((Component)obj2).gameObject : null) ?? throw new ArgumentException("Could not find Screen Effect/Viewport/Content/Depth of Field");
				Transform obj3 = val.transform.Find("Screen Effect/Viewport/Content/Depth of Field/TextMeshPro Draw");
				_labelSource = ((obj3 != null) ? ((Component)obj3).gameObject : null) ?? throw new ArgumentException("Could not find Screen Effect/Viewport/Content/Depth of Field/TextMeshPro Draw");
				Transform obj4 = val.transform.Find("Screen Effect/Viewport/Content/Depth of Field/Toggle Draw");
				_toggleSource = ((obj4 != null) ? ((Component)obj4).gameObject : null) ?? throw new ArgumentException("Could not find Screen Effect/Viewport/Content/Depth of Field/Toggle Draw");
				Transform obj5 = val.transform.Find("Screen Effect/Viewport/Content/Depth of Field/Slider Focal Size");
				_sliderSource = ((obj5 != null) ? ((Component)obj5).gameObject : null) ?? throw new ArgumentException("Could not find Screen Effect/Viewport/Content/Depth of Field/Slider Focal Size");
				Transform obj6 = val.transform.Find("Screen Effect/Viewport/Content/Depth of Field/InputField Focal Size");
				_inputSource = ((obj6 != null) ? ((Component)obj6).gameObject : null) ?? throw new ArgumentException("Could not find Screen Effect/Viewport/Content/Depth of Field/InputField Focal Size");
				Transform obj7 = val.transform.Find("Screen Effect/Viewport/Content/Depth of Field/Button Focal Size Default");
				_buttonSource = ((obj7 != null) ? ((Component)obj7).gameObject : null) ?? throw new ArgumentException("Could not find Screen Effect/Viewport/Content/Depth of Field/Button Focal Size Default");
				Transform obj8 = val.transform.Find("Screen Effect/Viewport/Content/Amplify Color Effect/Dropdown Lut");
				_dropdownSource = ((obj8 != null) ? ((Component)obj8).gameObject : null) ?? throw new ArgumentException("Could not find Screen Effect/Viewport/Content/Amplify Color Effect/Dropdown Lut");
				Transform obj9 = val.transform.Find("Screen Effect/Viewport/Content/Amplify Occlusion Effect/Button Color");
				_colorPickerSource = ((obj9 != null) ? ((Component)obj9).gameObject : null) ?? throw new ArgumentException("Could not find Screen Effect/Viewport/Content/Amplify Occlusion Effect/Button Color");
				Sprite[] source = Resources.FindObjectsOfTypeAll<Sprite>();
				_expandSprite = source.FirstOrDefault((Sprite r) => ((Object)r).name.Equals("sp_sn_09_00_05"));
				_collapseSprite = source.FirstOrDefault((Sprite r) => ((Object)r).name.Equals("sp_sn_09_00_03"));
				_wasInitialized = true;
			}
		}

		/// <summary>
		/// Create a new Screen Effects subcategory.
		/// </summary>
		/// <param name="labelText">Text that will appear on the header of the category</param>
		public SceneEffectsCategory(string labelText)
		{
			//IL_013b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0145: Expected O, but got Unknown
			//IL_0160: Unknown result type (might be due to invalid IL or missing references)
			//IL_0167: Expected O, but got Unknown
			SceneEffectsCategory sceneEffectsCategory = this;
			Initialize();
			Header = Object.Instantiate<GameObject>(_headerSource);
			((Object)Header).name = "Image " + labelText;
			Header.transform.SetParent(_headerSource.transform.parent, false);
			TextMeshProUGUI componentInChildren = Header.GetComponentInChildren<TextMeshProUGUI>();
			((TMP_Text)componentInChildren).text = labelText;
			Content = Object.Instantiate<GameObject>(_contentSource);
			((Object)Content).name = labelText;
			Content.transform.SetParent(_contentSource.transform.parent, false);
			VerticalLayoutGroup component = Content.GetComponent<VerticalLayoutGroup>();
			Object.DestroyImmediate((Object)(object)component);
			LayoutElement component2 = Content.GetComponent<LayoutElement>();
			component2.preferredHeight = 0f;
			component2.preferredWidth = 375f;
			Button button = Header.GetComponentInChildren<Button>();
			((UnityEvent)button.onClick).AddListener((UnityAction)delegate
			{
				sceneEffectsCategory.Content.SetActive(!sceneEffectsCategory.Content.activeSelf);
				((Selectable)button).image.sprite = (sceneEffectsCategory.Content.activeSelf ? _collapseSprite : _expandSprite);
			});
			foreach (Transform item in Content.transform)
			{
				Transform val = item;
				Object.Destroy((Object)(object)((Component)val).gameObject);
			}
		}

		/// <summary>
		/// Add a label to the category, can be used for sectioning.
		/// </summary>
		/// <param name="text">Label text</param>
		/// <returns>Instance of the LabelSet</returns>
		public SceneEffectsLabelSet AddLabelSet(string text)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0077: Unknown result type (might be due to invalid IL or missing references)
			RectTransform val = new GameObject().AddComponent<RectTransform>();
			((Object)val).name = text;
			((Transform)val).SetParent(Content.transform, false);
			((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(SetPosDelayed(((Component)val).transform, GetCurrentOffset()));
			TextMeshProUGUI component = Object.Instantiate<GameObject>(_labelSource).GetComponent<TextMeshProUGUI>();
			((TMP_Text)component).transform.SetParent(((Component)val).transform, false);
			((TMP_Text)component).transform.localPosition = new Vector3(4f, 0f, 0f);
			SceneEffectsLabelSet sceneEffectsLabelSet = new SceneEffectsLabelSet(component, text);
			Labels.Add(sceneEffectsLabelSet);
			CorrectCategoryScale();
			return sceneEffectsLabelSet;
		}

		/// <summary>
		/// Add a toggle to this Screen Effects subcategory.
		/// </summary>
		/// <param name="text">Label text</param>
		/// <param name="setter">Method to be called when the toggle changes value</param>
		/// <param name="initialValue">Initial state of the toggle</param>
		/// <returns>Instance of the ToggleSet</returns>
		public SceneEffectsToggleSet AddToggleSet(string text, Action<bool> setter, bool initialValue)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0077: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
			RectTransform val = new GameObject().AddComponent<RectTransform>();
			((Object)val).name = text;
			((Transform)val).SetParent(Content.transform, false);
			((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(SetPosDelayed(((Component)val).transform, GetCurrentOffset()));
			TextMeshProUGUI component = Object.Instantiate<GameObject>(_labelSource).GetComponent<TextMeshProUGUI>();
			((TMP_Text)component).transform.SetParent(((Component)val).transform, false);
			((TMP_Text)component).transform.localPosition = new Vector3(4f, 0f, 0f);
			Toggle component2 = Object.Instantiate<GameObject>(_toggleSource).GetComponent<Toggle>();
			((Component)component2).transform.SetParent(((Component)val).transform, false);
			((Component)component2).transform.localPosition = new Vector3(160f, 0f, 0f);
			SceneEffectsToggleSet sceneEffectsToggleSet = new SceneEffectsToggleSet(component, component2, text, setter, initialValue);
			Toggles.Add(sceneEffectsToggleSet);
			CorrectCategoryScale();
			return sceneEffectsToggleSet;
		}

		/// <summary>
		/// Add a slider with text box to this Screen Effects subcategory.
		/// </summary>
		/// <param name="text">Label text</param>
		/// <param name="setter">Method to be called when the slider or text box changes value</param>
		/// <param name="initialValue">Initial value of the slider and text box</param>
		/// <param name="sliderMinimum">Minimum value the slider can slide. Can be overriden by the user typing in to the text box if EnforceSliderMinimum is set to false.</param>
		/// <param name="sliderMaximum">Maximum value the slider can slide. Can be overriden by the user typing in to the text box if EnforceSliderMaximum is set to false.</param>
		/// <returns>Instance of the SliderSet</returns>
		public SceneEffectsSliderSet AddSliderSet(string text, Action<float> setter, float initialValue, float sliderMinimum, float sliderMaximum)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0077: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
			//IL_013d: Unknown result type (might be due to invalid IL or missing references)
			RectTransform val = new GameObject().AddComponent<RectTransform>();
			((Object)val).name = text;
			((Transform)val).SetParent(Content.transform, false);
			((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(SetPosDelayed(((Component)val).transform, GetCurrentOffset()));
			TextMeshProUGUI component = Object.Instantiate<GameObject>(_labelSource).GetComponent<TextMeshProUGUI>();
			((TMP_Text)component).transform.SetParent(((Component)val).transform, false);
			((TMP_Text)component).transform.localPosition = new Vector3(4f, 0f, 0f);
			Slider component2 = Object.Instantiate<GameObject>(_sliderSource).GetComponent<Slider>();
			((Component)component2).transform.SetParent(((Component)val).transform, false);
			((Component)component2).transform.localPosition = new Vector3(160f, 0f, 0f);
			InputField component3 = Object.Instantiate<GameObject>(_inputSource).GetComponent<InputField>();
			((Component)component3).transform.SetParent(((Component)val).transform, false);
			((Component)component3).transform.localPosition = new Vector3(295f, -10f, 0f);
			Button component4 = Object.Instantiate<GameObject>(_buttonSource).GetComponent<Button>();
			((Component)component4).transform.SetParent(((Component)val).transform, false);
			((Component)component4).transform.localPosition = new Vector3(340f, 0f, 0f);
			SceneEffectsSliderSet sceneEffectsSliderSet = new SceneEffectsSliderSet(component, component2, component3, component4, text, setter, initialValue, sliderMinimum, sliderMaximum);
			Sliders.Add(sceneEffectsSliderSet);
			CorrectCategoryScale();
			return sceneEffectsSliderSet;
		}

		/// <summary>
		/// Add a dropdown to this Screen Effects subcategory.
		/// </summary>
		/// <param name="text">Label text</param>
		/// <param name="setter">Method to be called when the dropdown selection changes.</param>
		/// <param name="options">A list of the options to display in the dropdown.</param>
		/// <param name="initialValue">The initial value to be selected in the dropdown.</param>
		/// <returns>Instance of the DropdownSet</returns>
		public SceneEffectsDropdownSet AddDropdownSet(string text, Action<int> setter, List<string> options, string initialValue)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0077: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
			RectTransform val = new GameObject().AddComponent<RectTransform>();
			((Object)val).name = text;
			((Transform)val).SetParent(Content.transform, false);
			((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(SetPosDelayed(((Component)val).transform, GetCurrentOffset()));
			TextMeshProUGUI component = Object.Instantiate<GameObject>(_labelSource).GetComponent<TextMeshProUGUI>();
			((TMP_Text)component).transform.SetParent(((Component)val).transform, false);
			((TMP_Text)component).transform.localPosition = new Vector3(4f, 0f, 0f);
			Dropdown component2 = Object.Instantiate<GameObject>(_dropdownSource).GetComponent<Dropdown>();
			((Component)component2).transform.SetParent(((Component)val).transform, false);
			((Component)component2).transform.localPosition = new Vector3(160f, 0f, 0f);
			SceneEffectsDropdownSet sceneEffectsDropdownSet = new SceneEffectsDropdownSet(component, component2, text, setter, options, initialValue);
			Dropdowns.Add(sceneEffectsDropdownSet);
			CorrectCategoryScale();
			return sceneEffectsDropdownSet;
		}

		/// <summary>
		/// Add a color picker to this category.
		/// </summary>
		/// <param name="text">The UI label text.</param>
		/// <param name="setter">Function to be called when the color changes.</param>
		/// <param name="initialValue">The initial color to display.</param>
		/// <returns>Instance of the ColorPickerSet</returns>
		public SceneEffectsColorPickerSet AddColorPickerSet(string text, Action<Color> setter, Color initialValue)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0077: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
			RectTransform val = new GameObject().AddComponent<RectTransform>();
			((Object)val).name = text;
			((Transform)val).SetParent(Content.transform, false);
			((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(SetPosDelayed(((Component)val).transform, GetCurrentOffset()));
			TextMeshProUGUI component = Object.Instantiate<GameObject>(_labelSource).GetComponent<TextMeshProUGUI>();
			((TMP_Text)component).transform.SetParent(((Component)val).transform, false);
			((TMP_Text)component).transform.localPosition = new Vector3(4f, 0f, 0f);
			Button component2 = Object.Instantiate<GameObject>(_colorPickerSource).GetComponent<Button>();
			((Component)component2).transform.SetParent(((Component)val).transform, false);
			((Component)component2).transform.localPosition = new Vector3(160f, 0f, 0f);
			SceneEffectsColorPickerSet sceneEffectsColorPickerSet = new SceneEffectsColorPickerSet(component, component2, text, setter, initialValue);
			ColorPickers.Add(sceneEffectsColorPickerSet);
			CorrectCategoryScale();
			return sceneEffectsColorPickerSet;
		}

		private void CorrectCategoryScale()
		{
			LayoutElement component = Content.GetComponent<LayoutElement>();
			component.preferredHeight += 25f;
		}

		private static IEnumerator SetPosDelayed(Transform tr, float offset)
		{
			while (!((Component)tr).gameObject.activeInHierarchy)
			{
				yield return (object)new WaitForSeconds(1f);
			}
			yield return CoroutineUtils.WaitForEndOfFrame;
			Vector3 localPosition = default(Vector3);
			((Vector3)(ref localPosition))..ctor(0f, offset, 0f);
			tr.localPosition = localPosition;
		}

		private float GetCurrentOffset()
		{
			return -25f * (float)(Toggles.Count + Sliders.Count + Dropdowns.Count + ColorPickers.Count + Labels.Count);
		}
	}
	/// <summary>
	/// A container for the value of a slider, associated label, slider, textbox, and reset button UI elements, and the setter method that triggers on value change.
	/// </summary>
	public class SceneEffectsSliderSet
	{
		private float _currentValue;

		private bool _eventsEnabled;

		private string _text;

		private float _sliderMinimum;

		private float _sliderMaximum;

		/// <summary>
		/// Show the input field for typing in values.
		/// todo Not actually working?
		/// </summary>
		public bool ShowInput;

		/// <summary>
		/// Show the reset button.
		/// todo Not actually working?
		/// </summary>
		public bool ShowButton;

		/// <summary>
		/// Label UI element.
		/// </summary>
		public TextMeshProUGUI Label { get; private set; }

		/// <summary>
		/// Slider UI element.
		/// </summary>
		public Slider Slider { get; private set; }

		/// <summary>
		/// Input field UI element.
		/// </summary>
		public InputField Input { get; private set; }

		/// <summary>
		/// Reset button UI element.
		/// </summary>
		public Button Button { get; private set; }

		/// <summary>
		/// Method called when the value of the toggle is changed.
		/// </summary>
		public Action<float> Setter { get; set; }

		/// <summary>
		/// Initial state of the toggle.
		/// </summary>
		public float InitialValue { get; set; }

		/// <summary>
		/// Minimum value the slider can slide. Can be overriden by the user typing in the textbox if EnforceSliderMinimum is set to false.
		/// </summary>
		public float SliderMinimum
		{
			get
			{
				return _sliderMinimum;
			}
			set
			{
				_sliderMinimum = value;
				Slider.minValue = value;
			}
		}

		/// <summary>
		/// Maximum value the slider can slide. Can be overriden by the user typing in the textbox if EnforceSliderMaximum is set to false.
		/// </summary>
		public float SliderMaximum
		{
			get
			{
				return _sliderMaximum;
			}
			set
			{
				_sliderMaximum = value;
				Slider.maxValue = value;
			}
		}

		/// <summary>
		/// Whether to enforce the SliderMinimum value. If false, users can type values in to the textbox that exceed the minimum value.
		/// </summary>
		public bool EnforceSliderMinimum { get; set; } = true;

		/// <summary>
		/// Whether to enforce the SliderMaximum value. If false, users can type values in to the textbox that exceed the maximum value.
		/// </summary>
		public bool EnforceSliderMaximum { get; set; } = true;

		/// <summary>
		/// Get or set the text of the label.
		/// </summary>
		public string Text
		{
			get
			{
				return _text;
			}
			set
			{
				_text = value;
				((TMP_Text)Label).text = value;
			}
		}

		/// <summary>
		/// Get or set the value of the toggle.
		/// </summary>
		public float Value
		{
			get
			{
				return GetValue();
			}
			set
			{
				SetValue(value);
			}
		}

		/// <summary>
		/// Create a new SliderSet. Typically you want to use SceneEffectsCategory.AddSliderSet instead of creating these manually.
		/// </summary>
		/// <param name="label">Label UI element</param>
		/// <param name="slider">Slider UI element</param>
		/// <param name="text">Label text</param>
		/// <param name="setter">Method that will be called on value change</param>
		/// <param name="initialValue">Initial value of the slider and textbox</param>
		/// <param name="sliderMinimum">Minimum value of the slider and textbox</param>
		/// <param name="sliderMaximum">Maximum value of the slider and textbox</param>
		public SceneEffectsSliderSet(TextMeshProUGUI label, Slider slider, string text, Action<float> setter, float initialValue, float sliderMinimum, float sliderMaximum)
		{
			Label = label;
			Slider = slider;
			Text = text;
			Setter = setter;
			InitialValue = initialValue;
			SliderMinimum = sliderMinimum;
			SliderMaximum = sliderMaximum;
			ShowInput = false;
			ShowButton = false;
			Init();
		}

		/// <summary>
		/// Create a new SliderSet. Typically you want to use SceneEffectsCategory.AddSliderSet instead of creating these manually.
		/// </summary>
		/// <param name="label">Label UI element</param>
		/// <param name="slider">Slider UI element</param>
		/// <param name="input">Input field UI element</param>
		/// <param name="button">Reset button UI element</param>
		/// <param name="text">Label text</param>
		/// <param name="setter">Method that will be called on value change</param>
		/// <param name="initialValue">Initial value of the slider and textbox</param>
		/// <param name="sliderMinimum">Minimum value of the slider and textbox</param>
		/// <param name="sliderMaximum">Maximum value of the slider and textbox</param>
		public SceneEffectsSliderSet(TextMeshProUGUI label, Slider slider, InputField input, Button button, string text, Action<float> setter, float initialValue, float sliderMinimum, float sliderMaximum)
		{
			Label = label;
			Slider = slider;
			Input = input;
			Button = button;
			Text = text;
			Setter = setter;
			InitialValue = initialValue;
			SliderMinimum = sliderMinimum;
			SliderMaximum = sliderMaximum;
			ShowInput = true;
			ShowButton = true;
			Init();
		}

		private void Init()
		{
			//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fc: Expected O, but got Unknown
			((UnityEventBase)Slider.onValueChanged).RemoveAllListeners();
			if (ShowInput)
			{
				((UnityEventBase)Input.onValueChanged).RemoveAllListeners();
			}
			if (ShowInput)
			{
				((UnityEventBase)Input.onEndEdit).RemoveAllListeners();
			}
			if (ShowButton)
			{
				((UnityEventBase)Button.onClick).RemoveAllListeners();
			}
			Slider.maxValue = SliderMaximum;
			Slider.value = InitialValue;
			if (ShowInput)
			{
				Input.text = InitialValue.ToString(CultureInfo.InvariantCulture);
			}
			((UnityEvent<float>)(object)Slider.onValueChanged).AddListener((UnityAction<float>)delegate(float value)
			{
				if (_eventsEnabled)
				{
					SetValue(value);
				}
			});
			if (ShowInput)
			{
				((UnityEvent<string>)(object)Input.onEndEdit).AddListener((UnityAction<string>)delegate(string value)
				{
					if (_eventsEnabled)
					{
						SetValue(value);
					}
				});
			}
			((UnityEvent)Button.onClick).AddListener(new UnityAction(Reset));
			SetValue(InitialValue, triggerEvents: false);
			_eventsEnabled = true;
			((Object)((Component)Label).gameObject).name = "Label " + Text;
			((Object)((Component)Slider).gameObject).name = "Slider " + Text;
			if (ShowInput)
			{
				((Object)((Component)Input).gameObject).name = "InputField " + Text;
			}
			if (ShowButton)
			{
				((Object)((Component)Button).gameObject).name = "Button " + Text;
			}
		}

		/// <summary>
		/// Get the value of the slider set.
		/// </summary>
		/// <returns>Value of the slider set</returns>
		public float GetValue()
		{
			return _currentValue;
		}

		/// <summary>
		/// Set the value of the slider set, update the UI elements, and trigger the Setter method.
		/// </summary>
		/// <param name="value">Value to set the toggle set</param>
		public void SetValue(string value)
		{
			SetValue(value, triggerEvents: true);
		}

		/// <summary>
		/// Set the value of the slider set and update the UI elements.
		/// </summary>
		/// <param name="value">Value to set the toggle set</param>
		/// <param name="triggerEvents">Whether to trigger the Setter method</param>
		public void SetValue(string value, bool triggerEvents)
		{
			if (!float.TryParse(value, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
			{
				result = _currentValue;
			}
			SetValue(result, triggerEvents);
		}

		/// <summary>
		/// Set the value of the slider set, update the UI elements, and trigger the Setter method.
		/// </summary>
		/// <param name="value">Value to set the toggle set</param>
		public void SetValue(float value)
		{
			SetValue(value, triggerEvents: true);
		}

		/// <summary>
		/// Set the value of the slider set and update the UI elements.
		/// </summary>
		/// <param name="value">Value to set the toggle set</param>
		/// <param name="triggerEvents">Whether to trigger the Setter method</param>
		public void SetValue(float value, bool triggerEvents)
		{
			if (EnforceSliderMinimum && value < SliderMinimum)
			{
				value = SliderMinimum;
			}
			if (EnforceSliderMaximum && value > SliderMaximum)
			{
				value = SliderMaximum;
			}
			_eventsEnabled = false;
			_currentValue = value;
			Slider.value = value;
			if (ShowInput)
			{
				Input.text = value.ToString(CultureInfo.InvariantCulture);
			}
			_eventsEnabled = true;
			if (triggerEvents)
			{
				Setter(value);
			}
		}

		/// <summary>
		/// Reset the slider set to the initial value, update UI elements, and trigger the Setter method.
		/// </summary>
		public void Reset()
		{
			Reset(triggerEvents: true);
		}

		/// <summary>
		/// Reset the slider set to the initial value and update UI elements.
		/// </summary>
		/// <param name="triggerEvents">Whether to trigger the Setter method</param>
		public void Reset(bool triggerEvents)
		{
			_eventsEnabled = false;
			_currentValue = InitialValue;
			Slider.value = InitialValue;
			if (ShowInput)
			{
				Input.text = InitialValue.ToString(CultureInfo.InvariantCulture);
			}
			_eventsEnabled = true;
			if (triggerEvents)
			{
				Setter(InitialValue);
			}
		}
	}
	/// <summary>
	/// A container for the value of a dropdown, associated label and dropdown, and the setter method that triggers on value change.
	/// </summary>
	public class SceneEffectsDropdownSet
	{
		private int CurrentValue = -1;

		private bool EventsEnabled = true;

		private string _text;

		/// <summary>
		/// Label UI element.
		/// </summary>
		public TextMeshProUGUI Label { get; set; }

		/// <summary>
		/// DropDown UI element.
		/// </summary>
		public Dropdown Dropdown { get; set; }

		/// <summary>
		/// Method called when the value of the Dropdown is changed.
		/// </summary>
		public Action<int> Setter { get; set; }

		/// <summary>
		/// Get or set the text of the label.
		/// </summary>
		public string Text
		{
			get
			{
				return _text;
			}
			set
			{
				_text = value;
				((TMP_Text)Label).text = value;
			}
		}

		/// <summary>
		/// Get or set the value of the Dropdown.
		/// </summary>
		public int Value
		{
			get
			{
				return GetValue();
			}
			set
			{
				SetValue(value);
			}
		}

		/// <summary>
		/// Create a new Dropdown. Typically, you want to use SceneEffectsCategory.AddDropdown instead of creating these manually.
		/// </summary>
		/// <param name="label">Label UI element</param>
		/// <param name="dropdown">Dropdown component</param>
		/// <param name="text">Label text</param>
		/// <param name="setter">Method that will be called on value change</param>
		/// <param name="optionsList">List of options the Dropdown will display.</param>
		/// <param name="initialValue">The initial value to show on the Dropdown.</param>
		public SceneEffectsDropdownSet(TextMeshProUGUI label, Dropdown dropdown, string text, Action<int> setter, List<string> optionsList, string initialValue = "")
		{
			SceneEffectsDropdownSet sceneEffectsDropdownSet = this;
			Label = label;
			Dropdown = dropdown;
			Setter = setter;
			Dropdown.ClearOptions();
			Dropdown.AddOptions(optionsList);
			Text = text;
			if (!NullCheck.IsNullOrWhiteSpace(initialValue))
			{
				Dropdown.value = optionsList.FindIndex((string r) => r.Equals(initialValue));
				Dropdown.RefreshShownValue();
			}
			((UnityEventBase)Dropdown.onValueChanged).RemoveAllListeners();
			((UnityEvent<int>)(object)Dropdown.onValueChanged).AddListener((UnityAction<int>)delegate(int value)
			{
				if (sceneEffectsDropdownSet.EventsEnabled)
				{
					sceneEffectsDropdownSet.Value = value;
				}
			});
			((Object)((Component)Label).gameObject).name = "Label " + Text;
			((Object)((Component)Dropdown).gameObject).name = "Dropdown " + Text;
		}

		/// <summary>
		/// Get the value of the Dropdown.
		/// </summary>
		/// <returns>Value of the Dropdown</returns>
		public int GetValue()
		{
			return CurrentValue;
		}

		/// <summary>
		/// Set the value of the Dropdown and trigger the Setter method.
		/// </summary>
		/// <param name="value">Value to set the Dropdown</param>
		public void SetValue(int value)
		{
			SetValue(value, triggerEvents: true);
		}

		/// <summary>
		/// Set the value of the Dropdown.
		/// </summary>
		/// <param name="value">Value to set the Dropdown</param>
		/// <param name="triggerEvents">Whether to trigger the Setter method</param>
		public void SetValue(int value, bool triggerEvents)
		{
			EventsEnabled = false;
			CurrentValue = value;
			Dropdown.value = value;
			Dropdown.RefreshShownValue();
			EventsEnabled = true;
			if (triggerEvents)
			{
				Setter(value);
			}
		}
	}
	/// <summary>
	/// Add custom buttons to studio toolbars.
	/// You can find a button template here https://gitgoon.dev/IllusionMods/IllusionModdingAPI/blob/master/doc/studio%20icon%20template.png
	/// </summary>
	[Obsolete("Use ToolbarManager instead")]
	public static class CustomToolbarButtons
	{
		private static readonly HashSet<string> _usedNames = new HashSet<string>();

		/// <summary>
		/// Add a toggle button to the top of the left studio toolbar.
		/// Clicking on the button will toggle it between being on and off.
		/// </summary>
		/// <param name="iconTex">
		/// A 32x32 icon used for the button.
		/// You can find a template here
		/// https://gitgoon.dev/IllusionMods/IllusionModdingAPI/blob/master/doc/studio%20icon%20template.png
		/// For best performance and smallest size save your thumbnail as 8bit grayscale png (or indexed if you need colors) with no alpha channel.
		/// </param>
		/// <param name="initialValue">Initial state of the toggle.</param>
		/// <param name="onValueChanged">
		/// Action fired each time user clicks on the toggle button.
		/// The value is true if the toggle is enabled by the click, false if disabled.
		/// </param>
		[Obsolete("Use other AddLeftToolbarToggle overloads")]
		public static ToolbarToggle AddLeftToolbarToggle(Texture2D iconTex, bool initialValue = false, Action<bool> onValueChanged = null)
		{
			if ((Object)(object)iconTex == (Object)null)
			{
				throw new ArgumentNullException("iconTex");
			}
			SimpleToolbarToggle simpleToolbarToggle = new SimpleToolbarToggle(GetUniqueName(), null, () => iconTex, initialValue, (BaseUnityPlugin)(object)KoikatuAPI.Instance, onValueChanged);
			ToolbarManager.AddLeftToolbarControl(simpleToolbarToggle);
			return new ToolbarToggle(simpleToolbarToggle);
		}

		/// <summary>
		/// Add a simple button to the top of the left studio toolbar.
		/// </summary>
		/// <param name="iconTex">
		/// A 32x32 icon used for the button.
		/// You can find a template here
		/// https://github.com/ManlyMarco/QuickAccessBox/blob/master/Shared_QuickAccessBox/UI/toolbar-icon.png
		/// </param>
		/// <param name="onClicked">Action fired each time user clicks on the button</param>
		[Obsolete("Use other AddLeftToolbarToggle overloads")]
		public static ToolbarButton AddLeftToolbarButton(Texture2D iconTex, Action onClicked = null)
		{
			if ((Object)(object)iconTex == (Object)null)
			{
				throw new ArgumentNullException("iconTex");
			}
			Action<InputButton> onClicked2 = ((onClicked != null) ? ((Action<InputButton>)delegate(InputButton button)
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				if ((int)button == 0)
				{
					onClicked();
				}
			}) : null);
			SimpleToolbarButton simpleToolbarButton = new SimpleToolbarButton(GetUniqueName(), null, () => iconTex, (BaseUnityPlugin)(object)KoikatuAPI.Instance, onClicked2);
			ToolbarManager.AddLeftToolbarControl(simpleToolbarButton);
			return new ToolbarButton(simpleToolbarButton);
		}

		private static string GetUniqueName()
		{
			string text = (new StackTrace(2, fNeedFileInfo: false).GetFrames()?.Select((StackFrame x) => x.GetMethod()?.Module.Assembly).FirstOrDefault((Assembly x) => x != null && !x.FullName.StartsWith("Unity") && !x.FullName.StartsWith("System")))?.GetName().Name ?? "Unknown";
			string text2 = text;
			int num = 2;
			while (!_usedNames.Add(text))
			{
				text = text2 + num;
				num++;
			}
			return text;
		}
	}
	/// <summary>
	/// Custom toolbar toggle button. Add using <see cref="M:KKAPI.Studio.UI.CustomToolbarButtons.AddLeftToolbarToggle(UnityEngine.Texture2D,System.Boolean,System.Action{System.Boolean})" />.
	/// </summary>
	[Obsolete("Use other AddLeftToolbarToggle overloads with ToggleToolbarButton")]
	public class ToolbarToggle : BaseEditableGuiEntry<bool>
	{
		/// <summary>
		/// Initializes a new instance of the <see cref="T:KKAPI.Studio.UI.ToolbarToggle" /> class.
		/// </summary>
		/// <param name="target">The target toggle toolbar button.</param>
		public ToolbarToggle(SimpleToolbarToggle target)
			: base((MakerCategory)null, target.Toggled.Value, (BaseUnityPlugin)null)
		{
			ToolbarToggle toolbarToggle = this;
			_firingEnabled = true;
			ObservableExtensions.Subscribe<bool>(base.ValueChanged, (Action<bool>)delegate(bool b)
			{
				if (b != target.Toggled.Value)
				{
					target.Toggled.OnNext(b);
				}
			});
			ObservableExtensions.Subscribe<bool>((IObservable<bool>)target.Toggled, (Action<bool>)delegate(bool b)
			{
				if (b != toolbarToggle.Value)
				{
					toolbarToggle.Value = b;
				}
			});
			target.ControlCreated += delegate(GameObject go)
			{
				toolbarToggle._controlObjects.Clear();
				toolbarToggle._controlObjects.Add(go);
			};
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform subCategoryList)
		{
			return null;
		}
	}
	/// <summary>
	/// Custom toolbar button. Add using <see cref="M:KKAPI.Studio.UI.CustomToolbarButtons.AddLeftToolbarButton(UnityEngine.Texture2D,System.Action)" />.
	/// </summary>
	[Obsolete("Use other AddLeftToolbarToggle overloads with SimpleToolbarButton")]
	public class ToolbarButton : BaseGuiEntry
	{
		private readonly Subject<Unit> _clicked = new Subject<Unit>();

		/// <summary>
		/// Triggered when the button is clicked.
		/// </summary>
		public IObservable<Unit> Clicked => (IObservable<Unit>)_clicked;

		/// <summary>
		/// Initializes a new instance of the <see cref="T:KKAPI.Studio.UI.ToolbarButton" /> class.
		/// </summary>
		/// <param name="target">The target simple toolbar button.</param>
		internal ToolbarButton(SimpleToolbarButton target)
			: base(null, null)
		{
			ObservableExtensions.Subscribe<InputButton>((IObservable<InputButton>)target.OnClicked, (Action<InputButton>)delegate
			{
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				_clicked.OnNext(Unit.Default);
			});
			target.ControlCreated += delegate(GameObject go)
			{
				_controlObjects.Clear();
				_controlObjects.Add(go);
			};
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform subCategoryList)
		{
			return null;
		}
	}
}
namespace KKAPI.Studio.UI.Toolbars
{
	/// <summary>
	/// Base class for custom toolbar buttons in the studio UI.
	/// </summary>
	public abstract class ToolbarControlBase : IDisposable
	{
		/// <summary>
		/// Helper class to enable drag-and-drop reordering of toolbar buttons.
		/// </summary>
		protected sealed class DragHelper : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler
		{
			private ToolbarControlBase _owner;

			private ToolbarPosition _currentDragPosition;

			/// <summary>
			/// Sets up drag handling for a toolbar button.
			/// </summary>
			/// <param name="owner">The <see cref="T:KKAPI.Studio.UI.Toolbars.ToolbarControlBase" /> instance that owns the button.</param>
			/// <param name="buttonObject">The button <see cref="T:UnityEngine.GameObject" /> to enable dragging for.</param>
			/// <returns>The created <see cref="T:KKAPI.Studio.UI.Toolbars.ToolbarControlBase.DragHelper" /> component.</returns>
			public static DragHelper SetUpDragging(ToolbarControlBase owner, GameObject buttonObject)
			{
				if (owner == null)
				{
					throw new ArgumentNullException("owner");
				}
				if ((Object)(object)buttonObject == (Object)null)
				{
					throw new ArgumentNullException("buttonObject");
				}
				DragHelper dragHelper = buttonObject.GetComponent<DragHelper>() ?? buttonObject.AddComponent<DragHelper>();
				dragHelper._owner = owner;
				return dragHelper;
			}

			void IBeginDragHandler.OnBeginDrag(PointerEventData eventData)
			{
				_currentDragPosition = _owner.GetActualPosition();
				Button buttonObject = _owner.ButtonObject;
				if ((Object)(object)buttonObject == (Object)null)
				{
					throw new ArgumentNullException("button");
				}
				((Component)buttonObject).transform.SetAsLastSibling();
				((Behaviour)buttonObject).enabled = false;
			}

			void IDragHandler.OnDrag(PointerEventData eventData)
			{
				//IL_0012: Unknown result type (might be due to invalid IL or missing references)
				//IL_0018: Unknown result type (might be due to invalid IL or missing references)
				//IL_002a: Expected O, but got Unknown
				//IL_0035: Unknown result type (might be due to invalid IL or missing references)
				//IL_003a: Unknown result type (might be due to invalid IL or missing references)
				//IL_0054: Unknown result type (might be due to invalid IL or missing references)
				//IL_0059: Unknown result type (might be due to invalid IL or missing references)
				//IL_006a: Unknown result type (might be due to invalid IL or missing references)
				//IL_0072: Unknown result type (might be due to invalid IL or missing references)
				RectTransform rectTransform = _owner.RectTransform;
				Vector2 anchoredPosition = default(Vector2);
				RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)((Transform)rectTransform).parent, eventData.position, eventData.pressEventCamera, ref anchoredPosition);
				ref float x = ref anchoredPosition.x;
				float num = x;
				Rect rect = rectTransform.rect;
				x = num - ((Rect)(ref rect)).width / 2f;
				ref float y = ref anchoredPosition.y;
				float num2 = y;
				rect = rectTransform.rect;
				y = num2 + ((Rect)(ref rect)).height / 2f;
				rectTransform.anchoredPosition = anchoredPosition;
				_currentDragPosition = GetActualPosition(rectTransform.anchoredPosition);
			}

			void IEndDragHandler.OnEndDrag(PointerEventData eventData)
			{
				((Behaviour)_owner.ButtonObject).enabled = true;
				ToolbarControlBase[] allButtons = ToolbarManager.GetAllButtons(includeInvisible: false);
				Dictionary<int, ToolbarControlBase> dictionary = allButtons.Where((ToolbarControlBase b) => b.DesiredPosition.HasValue && b.DesiredPosition.Value.Row == _currentDragPosition.Row && b != _owner).ToDictionary((ToolbarControlBase b) => b.DesiredPosition.Value.Column, (ToolbarControlBase b) => b);
				if (dictionary.TryGetValue(_currentDragPosition.Column, out var value))
				{
					if (_currentDragPosition.Column >= 1 && !dictionary.ContainsKey(_currentDragPosition.Column - 1))
					{
						value.DesiredPosition = new ToolbarPosition(_currentDragPosition.Row, _currentDragPosition.Column - 1);
					}
					else
					{
						int num = _currentDragPosition.Column + 1;
						while (true)
						{
							value.DesiredPosition = new ToolbarPosition(_currentDragPosition.Row, num);
							if (!dictionary.TryGetValue(num, out value))
							{
								break;
							}
							num++;
						}
					}
				}
				_owner.SetDesiredPosition(_currentDragPosition);
			}
		}

		private static GameObject _existingButtonGo;

		private static Transform _allButtonParentTr;

		private static Vector2 _originPosition;

		private static readonly Vector2 _positionOffset = new Vector2(40f, 40f);

		private readonly GlobalTooltips.Tooltip _tooltip;

		private RectTransform _rectTransform;

		private readonly Func<Texture2D> _iconGetter;

		private Texture2D _iconTex;

		private protected RectTransform RectTransform
		{
			get
			{
				return _rectTransform;
			}
			set
			{
				if ((Object)(object)_rectTransform != (Object)(object)value)
				{
					_rectTransform = value;
					if (_tooltip != null)
					{
						GlobalTooltips.RegisterTooltip(((Component)_rectTransform).gameObject, _tooltip);
					}
				}
			}
		}

		/// <summary>
		/// Unique identifier for the button.
		/// </summary>
		public string ButtonID { get; }

		/// <summary>
		/// Text to display when hovering over the button.
		/// </summary>
		public string HoverText { get; }

		/// <summary>
		/// The plugin that owns this button.
		/// </summary>
		public BaseUnityPlugin Owner { get; }

		/// <summary>
		/// The icon texture for the button. Must be 32x32.
		/// </summary>
		public Texture2D IconTex
		{
			get
			{
				if (IsDisposed)
				{
					throw new ObjectDisposedException("ToolbarControlBase");
				}
				if ((Object)(object)_iconTex != (Object)null)
				{
					return _iconTex;
				}
				_iconTex = _iconGetter();
				if ((Object)(object)_iconTex == (Object)null)
				{
					throw new InvalidOperationException("Icon texture getter for " + ButtonID + " returned null");
				}
				if (((Texture)_iconTex).width != 32 || ((Texture)_iconTex).height != 32)
				{
					KoikatuAPI.Logger.LogWarning((object)$"Icon texture passed to {ButtonID} has wrong size, it should be 32x32 but is {((Texture)_iconTex).width}x{((Texture)_iconTex).height}");
				}
				return _iconTex;
			}
		}

		/// <summary>
		/// Which row and column to place the button in.
		/// For the bottom left toolbar, this is counted from bottom left corner of the screen.
		/// If null, the button position will be chosen automatically.
		/// </summary>
		public ToolbarPosition? DesiredPosition { get; internal set; }

		/// <summary>
		/// The Unity UI Button object for this toolbar button. Null until the button is created in the UI.
		/// </summary>
		public Button ButtonObject { get; protected set; }

		/// <summary>
		/// Whether the button is interactable.
		/// </summary>
		public BehaviorSubject<bool> Interactable { get; } = new BehaviorSubject<bool>(true);

		/// <summary>
		/// Whether the button is visible.
		/// </summary>
		public BehaviorSubject<bool> Visible { get; } = new BehaviorSubject<bool>(true);

		/// <summary>
		/// True if the button has been removed and needs to be recreated to be used again.
		/// </summary>
		public bool IsDisposed { get; private set; }

		internal event Action<GameObject> ControlCreated;

		/// <summary>
		/// Initializes a new instance of the <see cref="T:KKAPI.Studio.UI.Toolbars.ToolbarControlBase" /> class.
		/// </summary>
		/// <param name="buttonID">Unique button ID.</param>
		/// <param name="hoverText">Hover text for the button. null to disable.</param>
		/// <param name="iconGetter">
		/// Function to get the icon texture. It should be a 32x32 icon used for the button.
		/// You can find a template here
		/// https://gitgoon.dev/IllusionMods/IllusionModdingAPI/blob/master/doc/studio%20icon%20template.png
		/// For best performance and smallest size save your thumbnail as 8bit grayscale png (or indexed if you need colors) with
		/// no alpha channel.
		/// This func is always called on main thread, it may not be called if button is hidden by user.
		/// </param>
		/// <param name="owner">Plugin that owns the button.</param>
		protected ToolbarControlBase(string buttonID, string hoverText, Func<Texture2D> iconGetter, BaseUnityPlugin owner)
		{
			ButtonID = buttonID ?? throw new ArgumentNullException("buttonID");
			ButtonID = ButtonID.Trim();
			if (string.IsNullOrEmpty(ButtonID))
			{
				throw new ArgumentException("buttonID can't be empty", "buttonID");
			}
			if (ButtonID.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
			{
				throw new ArgumentException("buttonID contains invalid characters", "buttonID");
			}
			_iconGetter = iconGetter ?? throw new ArgumentNullException("iconGetter");
			Owner = owner ?? throw new ArgumentNullException("owner");
			HoverText = hoverText;
			if (!string.IsNullOrEmpty(hoverText))
			{
				_tooltip = new GlobalTooltips.Tooltip(hoverText);
			}
		}

		/// <summary>
		/// Destroys the button and cleans up resources.
		/// </summary>
		public virtual void Dispose()
		{
			if (!IsDisposed)
			{
				IsDisposed = true;
				ToolbarManager.RemoveControl(this);
				Visible?.Dispose();
				Interactable?.Dispose();
				Button buttonObject = ButtonObject;
				if (Object.op_Implicit((Object)(object)buttonObject))
				{
					Object.Destroy((Object)(object)((Component)buttonObject).gameObject);
				}
				Object.Destroy((Object)(object)_iconTex);
			}
		}

		/// <summary>
		/// Create the actual button control in the studio UI.
		/// </summary>
		protected internal virtual void CreateControl()
		{
			//IL_003d: Unknown result type (might be due to invalid IL or missing references)
			//IL_004c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0095: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
			if (IsDisposed)
			{
				throw new ObjectDisposedException("ToolbarControlBase");
			}
			if (Object.op_Implicit((Object)(object)ButtonObject))
			{
				return;
			}
			Texture2D iconTex = IconTex;
			Sprite sprite = Sprite.Create(iconTex, new Rect(0f, 0f, 32f, 32f), new Vector2(16f, 16f));
			GameObject val = Object.Instantiate<GameObject>(_existingButtonGo, _allButtonParentTr, false);
			((Object)val).name = "Button " + ButtonID + " (StudioAPI)";
			RectTransform = val.GetComponent<RectTransform>();
			((Transform)RectTransform).localScale = Vector3.one;
			Button component = ((Component)RectTransform).GetComponent<Button>();
			((UnityEventBase)(object)component.onClick).ActuallyRemoveAllListeners();
			Image image = ((Selectable)component).image;
			image.sprite = sprite;
			((Graphic)image).color = Color.white;
			ButtonObject = component;
			ObservableExtensions.Subscribe<bool>(Observable.SubscribeOnMainThread<bool>((IObservable<bool>)Interactable), (Action<bool>)delegate(bool b)
			{
				((Selectable)ButtonObject).interactable = b;
			});
			ObservableExtensions.Subscribe<bool>(Observable.SubscribeOnMainThread<bool>((IObservable<bool>)Visible), (Action<bool>)delegate(bool b)
			{
				GameObject gameObject = ((Component)ButtonObject).gameObject;
				if (gameObject.activeSelf != b)
				{
					gameObject.SetActive(b);
					ToolbarManager.RequestToolbarRelayout();
				}
			});
			DragHelper.SetUpDragging(this, val);
			this.ControlCreated?.Invoke(val);
		}

		/// <summary>
		/// Set the desired position of the button in the toolbar.
		/// If another button has already requested this position, this button may be moved to the right.
		/// </summary>
		public void SetDesiredPosition(int row, int column)
		{
			SetDesiredPosition(new ToolbarPosition(row, column));
		}

		/// <inheritdoc cref="M:KKAPI.Studio.UI.Toolbars.ToolbarControlBase.SetDesiredPosition(System.Int32,System.Int32)" />
		public void SetDesiredPosition(ToolbarPosition position)
		{
			if (IsDisposed)
			{
				throw new ObjectDisposedException("ToolbarControlBase");
			}
			DesiredPosition = position;
			ToolbarManager.RequestToolbarRelayout();
		}

		/// <summary>
		/// Clear the desired position and let the button be positioned automatically.
		/// </summary>
		public void ResetDesiredPosition()
		{
			DesiredPosition = null;
			ToolbarManager.RequestToolbarRelayout();
		}

		/// <summary>
		/// Set the actual transform position of the button.
		/// Returns true if the position is within screen bounds.
		/// </summary>
		internal bool SetActualPosition(ToolbarPosition position, bool setDesired)
		{
			//IL_005a: Unknown result type (might be due to invalid IL or missing references)
			if (IsDisposed)
			{
				throw new ObjectDisposedException("ToolbarControlBase");
			}
			Vector2 anchoredPosition = default(Vector2);
			((Vector2)(ref anchoredPosition))..ctor(_originPosition.x + (float)position.Column * _positionOffset.x, _originPosition.y + (float)position.Row * _positionOffset.y);
			RectTransform.anchoredPosition = anchoredPosition;
			bool flag = RectTransform.IsInsideScreenBounds(-5);
			if (setDesired)
			{
				DesiredPosition = (flag ? new ToolbarPosition?(position) : ((ToolbarPosition?)null));
			}
			return flag;
		}

		/// <summary>
		/// Gets the current position of the actual button object as placed in the toolbar.
		/// Use to see where the button ended up after layout (e.g. when desired position is null).
		/// </summary>
		protected internal ToolbarPosition GetActualPosition()
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			return GetActualPosition(RectTransform.anchoredPosition);
		}

		/// <summary>
		/// Gets the toolbar position of the specified anchoredPosition as if it was in the toolbar.
		/// </summary>
		internal static ToolbarPosition GetActualPosition(Vector2 anchoredPosition)
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_002a: Unknown result type (might be due to invalid IL or missing references)
			int num = Mathf.RoundToInt(anchoredPosition.y);
			int row = Mathf.RoundToInt(((float)num - _originPosition.y) / _positionOffset.y);
			int num2 = Mathf.RoundToInt(anchoredPosition.x);
			int column = Mathf.RoundToInt(((float)num2 - _originPosition.x) / _positionOffset.x);
			return new ToolbarPosition(row, column);
		}

		/// <summary>
		/// Initializes the toolbar and finds the origin position for custom buttons.
		/// </summary>
		internal static IEnumerable<ToolbarControlAdapter> InitToolbar()
		{
			//IL_0095: Unknown result type (might be due to invalid IL or missing references)
			//IL_009a: Unknown result type (might be due to invalid IL or missing references)
			if (Object.op_Implicit((Object)(object)_existingButtonGo))
			{
				return Enumerable.Empty<ToolbarControlAdapter>();
			}
			_existingButtonGo = GameObject.Find("StudioScene/Canvas System Menu/01_Button/Button Center");
			_allButtonParentTr = _existingButtonGo.transform.parent;
			List<RectTransform> source = ((IEnumerable)_allButtonParentTr).OfType<RectTransform>().ToList();
			RectTransform val = (from x in source
				orderby Mathf.RoundToInt(x.anchoredPosition.y), Mathf.RoundToInt(x.anchoredPosition.x)
				select x).First();
			_originPosition = val.anchoredPosition;
			return source.Select((RectTransform stockButton) => new ToolbarControlAdapter(((Component)stockButton).GetComponent<Button>()));
		}
	}
	internal static class ToolbarDataStorage
	{
		private static ConfigEntry<string> _positionSetting;

		private static readonly Dictionary<string, ToolbarPosition> _InitialPositions;

		private static ConfigEntry<string> _hiddenButtonIdsConfig;

		private static readonly HashSet<string> _HiddenIdsCache;

		/// <summary>
		/// Initializes the storage with the plugin configuration file.
		/// Must be called before accessing edit mode or hidden buttons logic.
		/// </summary>
		static ToolbarDataStorage()
		{
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_004e: Expected O, but got Unknown
			//IL_0097: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a1: Expected O, but got Unknown
			_InitialPositions = new Dictionary<string, ToolbarPosition>();
			_HiddenIdsCache = new HashSet<string>();
			ConfigFile config = ((BaseUnityPlugin)KoikatuAPI.Instance).Config;
			_positionSetting = config.Bind<string>("Toolbars", "LeftToolbarButtonPositions", "", new ConfigDescription("Stores desired positions of custom toolbar buttons. Remove to reset all button positions on next studio start.", (AcceptableValueBase)null, new object[1]
			{
				new BrowsableAttribute(browsable: false)
			}));
			_positionSetting.SettingChanged += delegate
			{
				RefreshButtonPositionCache();
			};
			RefreshButtonPositionCache();
			_hiddenButtonIdsConfig = config.Bind<string>("Toolbars", "LeftToolbarHiddenButtons", "", new ConfigDescription("List of Button IDs to hide.", (AcceptableValueBase)null, new object[1]
			{
				new BrowsableAttribute(browsable: false)
			}));
			_hiddenButtonIdsConfig.SettingChanged += delegate
			{
				RefreshHiddenCache();
				ToolbarManager.RequestToolbarRelayout();
			};
			RefreshHiddenCache();
		}

		public static void ResetHidden()
		{
			_hiddenButtonIdsConfig.Value = "";
		}

		public static void ResetPositions()
		{
			_positionSetting.Value = "";
		}

		private static void RefreshHiddenCache()
		{
			_HiddenIdsCache.Clear();
			if (_hiddenButtonIdsConfig == null || string.IsNullOrEmpty(_hiddenButtonIdsConfig.Value))
			{
				return;
			}
			string[] array = _hiddenButtonIdsConfig.Value.Split(new char[1] { '|' }, StringSplitOptions.RemoveEmptyEntries);
			string[] array2 = array;
			foreach (string text in array2)
			{
				string text2 = text.Trim();
				if (!string.IsNullOrEmpty(text2))
				{
					_HiddenIdsCache.Add(text2);
				}
			}
		}

		public static bool IsHidden(ToolbarControlBase button)
		{
			return _HiddenIdsCache.Contains(GetUniqueName(button));
		}

		public static void ToggleHidden(ToolbarControlBase button)
		{
			string uniqueName = GetUniqueName(button);
			if (_HiddenIdsCache.Remove(uniqueName))
			{
				KoikatuAPI.Logger.LogInfo((object)$"Unhiding button: {button}");
			}
			else
			{
				_HiddenIdsCache.Add(uniqueName);
				KoikatuAPI.Logger.LogInfo((object)$"Hiding button: {button}");
			}
			_hiddenButtonIdsConfig.Value = string.Join("|", _HiddenIdsCache.OrderBy((string id) => id).ToArray());
		}

		private static string GetUniqueName(ToolbarControlBase button)
		{
			string text = ((button is ToolbarControlAdapter) ? "BaseGame" : (((Object)(object)button.Owner == (Object)(object)KoikatuAPI.Instance) ? "Unknown" : button.Owner.Info.Metadata.GUID));
			return (text + "_" + button.ButtonID).ReplaceChars(null, Path.GetInvalidFileNameChars()).ReplaceChars("_", ' ', ':', '|');
		}

		private static string ReplaceChars(this string filename, string replacement, params char[] charsToReplace)
		{
			if (replacement == null)
			{
				return string.Concat(filename.Split(charsToReplace));
			}
			return string.Join(replacement, filename.Split(charsToReplace));
		}

		/// <summary>
		/// Applies saved position to a button if it exists in the initial config.
		/// </summary>
		public static void ApplyInitialPosition(ToolbarControlBase btn)
		{
			if (_InitialPositions.TryGetValue(GetUniqueName(btn), out var value))
			{
				btn.DesiredPosition = value;
			}
		}

		private static void RefreshButtonPositionCache()
		{
			string value = _positionSetting.Value;
			Dictionary<string, ToolbarPosition> initialPositions = _InitialPositions;
			initialPositions.Clear();
			if (string.IsNullOrEmpty(value))
			{
				return;
			}
			string[] array = value.Split(new char[1] { '|' }, StringSplitOptions.RemoveEmptyEntries);
			string[] array2 = array;
			foreach (string text in array2)
			{
				string[] array3 = text.Split(new char[1] { ':' }, StringSplitOptions.None);
				if (array3.Length == 3)
				{
					string text2 = array3[0];
					if (text2.Length > 0 && int.TryParse(array3[1], out var result) && int.TryParse(array3[2], out var result2))
					{
						if (!initialPositions.ContainsKey(text2))
						{
							initialPositions[text2] = new ToolbarPosition(result, result2);
						}
						else
						{
							KoikatuAPI.Logger.LogWarning((object)("Duplicate toolbar button position entry found during loading for ID: " + text2));
						}
						continue;
					}
				}
				KoikatuAPI.Logger.LogWarning((object)("Could not parse toolbar button position entry: " + text));
			}
		}

		/// <summary>
		/// Write to config
		/// </summary>
		public static void SaveButtonPositions(ICollection<ToolbarControlBase> buttons)
		{
			if (_positionSetting == null)
			{
				return;
			}
			HashSet<string> hashSet = new HashSet<string>();
			List<string> list = new List<string>(buttons.Count);
			foreach (ToolbarControlBase button in buttons)
			{
				if (button.DesiredPosition.HasValue)
				{
					string uniqueName = GetUniqueName(button);
					if (list.Contains(uniqueName))
					{
						hashSet.Add(uniqueName);
					}
					else
					{
						list.Add($"{uniqueName}:{button.DesiredPosition.Value.Row}:{button.DesiredPosition.Value.Column}");
					}
				}
			}
			if (hashSet.Count > 0)
			{
				KoikatuAPI.Logger.LogWarning((object)("Duplicate toolbar button IDs detected when saving: " + string.Join(", ", hashSet.ToArray()) + ". These settings will not be saved until the IDs are changed to be unique."));
				_positionSetting.Value = string.Join("|", (from x in list.Except(hashSet)
					orderby x
					select x).ToArray());
			}
			else
			{
				_positionSetting.Value = string.Join("|", list.OrderBy((string x) => x).ToArray());
			}
		}
	}
	/// <summary>
	/// Add custom buttons to studio toolbars. Thread-safe.
	/// You can find a button template in "\doc\studio icon template.png"
	/// </summary>
	public static class ToolbarManager
	{
		private class ContextMenuTrigger : MonoBehaviour, IPointerClickHandler, IEventSystemHandler
		{
			public void OnPointerClick(PointerEventData eventData)
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_0007: Invalid comparison between Unknown and I4
				if ((int)eventData.button == 1)
				{
					GlobalContextMenu.Show("Left Toolbar", _ContextMenuItems);
				}
			}
		}

		private sealed class ToolbarButtonEditOverlay : MonoBehaviour, IPointerClickHandler, IEventSystemHandler, IPointerDownHandler, IPointerUpHandler
		{
			private static readonly GlobalTooltips.Tooltip _Tooltip = new GlobalTooltips.Tooltip("Currently editing the toolbar.\nLeft-click to enable or disable a button (red = disabled).\nDrag to change button positions.Middle-click to exit edit mode.");

			public ToolbarControlBase TargetButtonControl;

			public bool IsButtonHidden;

			private Image _imageComponent;

			private void Awake()
			{
				_imageComponent = ((Component)this).GetComponent<Image>();
				GlobalTooltips.RegisterTooltip(((Component)this).gameObject, _Tooltip);
			}

			private void Update()
			{
				//IL_0084: Unknown result type (might be due to invalid IL or missing references)
				//IL_0055: Unknown result type (might be due to invalid IL or missing references)
				if (EditMode && (Object)(object)_imageComponent != (Object)null)
				{
					float num = Mathf.Sin(Time.time * (float)Math.PI);
					if (IsButtonHidden)
					{
						float num2 = 0.65f + 0.15f * num;
						((Graphic)_imageComponent).color = new Color(1f, 0f, 0f, num2);
					}
					else
					{
						float num3 = 0.25f + 0.15f * num;
						((Graphic)_imageComponent).color = new Color(1f, 1f, 1f, num3);
					}
				}
			}

			private void ToggleHide()
			{
				if (TargetButtonControl != null)
				{
					ToolbarDataStorage.ToggleHidden(TargetButtonControl);
				}
			}

			public void OnPointerClick(PointerEventData eventData)
			{
				//IL_0012: Unknown result type (might be due to invalid IL or missing references)
				//IL_0018: Invalid comparison between Unknown and I4
				if (EditMode && !eventData.dragging)
				{
					if ((int)eventData.button == 2)
					{
						EditMode = false;
					}
					else
					{
						ToggleHide();
					}
				}
			}

			public void OnPointerUp(PointerEventData eventData)
			{
			}

			public void OnPointerDown(PointerEventData eventData)
			{
			}
		}

		private static readonly HashSet<ToolbarControlBase> _Buttons = new HashSet<ToolbarControlBase>();

		private static bool _studioLoaded;

		private static bool _dirty;

		private static bool _editMode;

		private static readonly GlobalContextMenu.Entry[] _ContextMenuItems = new GlobalContextMenu.Entry[3]
		{
			GlobalContextMenu.Entry.Create(delegate
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				//IL_0005: Unknown result type (might be due to invalid IL or missing references)
				//IL_0026: Unknown result type (might be due to invalid IL or missing references)
				//IL_003f: Expected O, but got Unknown
				//IL_000d: Unknown result type (might be due to invalid IL or missing references)
				//IL_0047: Unknown result type (might be due to invalid IL or missing references)
				Color backgroundColor = GUI.backgroundColor;
				if (EditMode)
				{
					GUI.backgroundColor = Color.cyan;
				}
				bool flag = GUILayout.Toggle(EditMode, new GUIContent("Edit Mode", "Allows you to hide unnecessary buttons from the left toolbar."), GUIStyle.op_Implicit("Button"), Array.Empty<GUILayoutOption>());
				if (EditMode)
				{
					GUI.backgroundColor = backgroundColor;
				}
				if (flag != EditMode)
				{
					EditMode = flag;
					RequestToolbarRelayout();
					return true;
				}
				return false;
			}),
			GlobalContextMenu.Entry.Create(new GUIContent("Rearrange buttons", "Discard current button positions and line them up along the edge of the screen."), delegate
			{
				ToolbarDataStorage.ResetPositions();
				foreach (ToolbarControlBase button in _Buttons)
				{
					button.DesiredPosition = null;
				}
				RequestToolbarRelayout();
			}),
			GlobalContextMenu.Entry.Create(new GUIContent("Show all buttons", "Reset state of all buttons to be visible."), ToolbarDataStorage.ResetHidden)
		};

		private static bool EditMode
		{
			get
			{
				return _editMode;
			}
			set
			{
				if (_editMode != value)
				{
					_editMode = value;
					RequestToolbarRelayout();
				}
			}
		}

		/// <summary>
		/// Adds a custom toolbar toggle button to the left toolbar.
		/// </summary>
		/// <param name="button">The button control to add.</param>
		/// <returns>True if added successfully, false otherwise.</returns>
		public static bool AddLeftToolbarControl(ToolbarControlBase button)
		{
			if (button == null)
			{
				throw new ArgumentNullException("button");
			}
			if (button.IsDisposed)
			{
				throw new ObjectDisposedException("button");
			}
			if (!StudioAPI.InsideStudio)
			{
				KoikatuAPI.Logger.LogDebug((object)("Tried to run StudioAPI.AddLeftToolbarToggle for " + button.ButtonID + " outside of studio!"));
				return false;
			}
			lock (_Buttons)
			{
				if (_Buttons.Add(button))
				{
					ToolbarDataStorage.ApplyInitialPosition(button);
					RequestToolbarRelayout();
					return true;
				}
			}
			return false;
		}

		/// <summary>
		/// Removes the button from the toolbar and destroys it. The button must be recreated to be used again.
		/// If you want to temporarily hide a button, set its Visible property to false instead.
		/// </summary>
		/// <param name="toolbarControlBase">The button to remove.</param>
		public static void RemoveControl(ToolbarControlBase toolbarControlBase)
		{
			lock (_Buttons)
			{
				_Buttons.Remove(toolbarControlBase);
				toolbarControlBase.Dispose();
			}
		}

		/// <summary>
		/// Get an array of all toolbar buttons added so far.
		/// </summary>
		/// <param name="includeInvisible">If true, returns hidden buttons as well.</param>
		/// <returns>Array of buttons.</returns>
		public static ToolbarControlBase[] GetAllButtons(bool includeInvisible)
		{
			lock (_Buttons)
			{
				return includeInvisible ? _Buttons.ToArray() : _Buttons.Where((ToolbarControlBase x) => x.Visible.Value).ToArray();
			}
		}

		/// <summary>
		/// Queues an update of the toolbar interface layout, which will be done on the next frame if necessary.
		/// Shouldn't need to be called manually unless button positions are changed externally.
		/// </summary>
		public static void RequestToolbarRelayout()
		{
			lock (_Buttons)
			{
				if (_studioLoaded && !_dirty)
				{
					_dirty = true;
					ThreadingHelper.Instance.StartSyncInvoke((Action)UpdateInterface);
				}
			}
		}

		/// <summary>
		/// Called when the studio scene is loaded. Initializes and updates the toolbar interface. Must be called on main thread.
		/// </summary>
		internal static void OnStudioLoaded()
		{
			lock (_Buttons)
			{
				_dirty = true;
				foreach (ToolbarControlAdapter item in ToolbarControlBase.InitToolbar())
				{
					_Buttons.Add(item);
					ToolbarDataStorage.ApplyInitialPosition(item);
				}
				_studioLoaded = true;
				UpdateInterface();
			}
			GameObject val = GameObject.Find("StudioScene/Canvas System Menu/00_Draw/Button Manipulate");
			if ((Object)(object)val != (Object)null)
			{
				val.AddComponent<ContextMenuTrigger>();
			}
		}

		private static void UpdateInterface()
		{
			//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
			//IL_0103: Expected O, but got Unknown
			//IL_0133: Unknown result type (might be due to invalid IL or missing references)
			//IL_013f: Unknown result type (might be due to invalid IL or missing references)
			//IL_014b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0157: Unknown result type (might be due to invalid IL or missing references)
			lock (_Buttons)
			{
				if (!_studioLoaded || !_dirty)
				{
					return;
				}
				HashSet<ToolbarPosition> hashSet = new HashSet<ToolbarPosition>();
				List<ToolbarControlBase> list = new List<ToolbarControlBase>();
				IOrderedEnumerable<ToolbarControlBase> orderedEnumerable = from x in _Buttons
					orderby x is ToolbarControlAdapter descending, x.ButtonID, x.Owner.Info.Metadata.GUID
					select x;
				foreach (ToolbarControlBase item in orderedEnumerable)
				{
					item.CreateControl();
					Button buttonObject = item.ButtonObject;
					if (!Object.op_Implicit((Object)(object)buttonObject))
					{
						continue;
					}
					Transform val = ((Component)buttonObject).transform.Find("HiderOverlay");
					GameObject val2;
					ToolbarButtonEditOverlay toolbarButtonEditOverlay;
					if ((Object)(object)val == (Object)null)
					{
						val2 = new GameObject("HiderOverlay");
						val2.transform.SetParent(((Component)buttonObject).transform, false);
						Image val3 = val2.AddComponent<Image>();
						((Graphic)val3).raycastTarget = true;
						RectTransform component = val2.GetComponent<RectTransform>();
						component.anchorMin = Vector2.zero;
						component.anchorMax = Vector2.one;
						component.offsetMin = Vector2.zero;
						component.offsetMax = Vector2.zero;
						toolbarButtonEditOverlay = val2.AddComponent<ToolbarButtonEditOverlay>();
					}
					else
					{
						val2 = ((Component)val).gameObject;
						toolbarButtonEditOverlay = val2.GetComponent<ToolbarButtonEditOverlay>();
					}
					toolbarButtonEditOverlay.TargetButtonControl = item;
					val2.transform.SetAsLastSibling();
					bool flag = ToolbarDataStorage.IsHidden(item);
					if (EditMode)
					{
						val2.SetActive(true);
						toolbarButtonEditOverlay.IsButtonHidden = flag;
						if (!((Component)buttonObject).gameObject.activeSelf)
						{
							((Component)buttonObject).gameObject.SetActive(true);
						}
					}
					else
					{
						val2.SetActive(false);
						if (flag)
						{
							if (((Component)buttonObject).gameObject.activeSelf)
							{
								((Component)buttonObject).gameObject.SetActive(false);
							}
							continue;
						}
						bool value = item.Visible.Value;
						if (((Component)buttonObject).gameObject.activeSelf != value)
						{
							((Component)buttonObject).gameObject.SetActive(value);
						}
						if (!value)
						{
							continue;
						}
					}
					if (item.DesiredPosition.HasValue)
					{
						ToolbarPosition toolbarPosition = item.DesiredPosition.Value;
						while (hashSet.Contains(toolbarPosition))
						{
							toolbarPosition = new ToolbarPosition(toolbarPosition.Row, toolbarPosition.Column + 1);
						}
						if (item.SetActualPosition(toolbarPosition, setDesired: true))
						{
							hashSet.Add(toolbarPosition);
						}
						else
						{
							list.Add(item);
						}
					}
					else
					{
						list.Add(item);
					}
				}
				int num = 0;
				foreach (ToolbarControlBase item2 in list)
				{
					ToolbarPosition toolbarPosition2;
					do
					{
						int row = num / 2;
						int column = num % 2;
						toolbarPosition2 = new ToolbarPosition(row, column);
						num++;
					}
					while (hashSet.Contains(toolbarPosition2));
					item2.SetActualPosition(toolbarPosition2, setDesired: false);
					hashSet.Add(toolbarPosition2);
				}
				_dirty = false;
				ToolbarDataStorage.SaveButtonPositions(_Buttons);
			}
		}
	}
	/// <summary>
	/// Simple toolbar button that triggers an action when clicked.
	/// </summary>
	public class SimpleToolbarButton : ToolbarControlBase
	{
		/// <summary>
		/// Observable triggered when the button is clicked.
		/// </summary>
		public Subject<InputButton> OnClicked { get; }

		/// <summary>
		/// Initializes a new instance of the <see cref="T:KKAPI.Studio.UI.Toolbars.SimpleToolbarButton" /> class.
		/// </summary>
		/// <inheritdoc />
		/// <param name="onClicked">Action to invoke when clicked.</param>
		public SimpleToolbarButton(string buttonID, string hoverText, Func<Texture2D> iconGetter, BaseUnityPlugin owner, Action<InputButton> onClicked = null)
			: base(buttonID, hoverText, iconGetter, owner)
		{
			OnClicked = new Subject<InputButton>();
			if (onClicked != null)
			{
				ObservableExtensions.Subscribe<InputButton>((IObservable<InputButton>)OnClicked, onClicked);
			}
		}

		/// <inheritdoc />
		protected internal override void CreateControl()
		{
			if (Object.op_Implicit((Object)(object)base.ButtonObject))
			{
				return;
			}
			base.CreateControl();
			ObservableExtensions.Subscribe<PointerEventData>(ObservableTriggerExtensions.OnPointerClickAsObservable((UIBehaviour)(object)((Selectable)base.ButtonObject).image), (Action<PointerEventData>)delegate(PointerEventData data)
			{
				//IL_0021: Unknown result type (might be due to invalid IL or missing references)
				if (((UIBehaviour)base.ButtonObject).IsActive() && ((Selectable)base.ButtonObject).IsInteractable())
				{
					OnClicked.OnNext(data.button);
				}
			});
		}
	}
	/// <summary>
	/// Wrapper for stock game toolbar buttons to allow unified handling.
	/// </summary>
	internal sealed class ToolbarControlAdapter : ToolbarControlBase
	{
		private static readonly Dictionary<string, string> _BaseGameTooltips = new Dictionary<string, string>
		{
			{ "Button Camera", "Switch between free and locked camera.\nTo adjust the free camera hold Left/Right/Both mouse buttons and move." },
			{ "Button Center", "Toggle showing the camera center point when moving the camera." },
			{ "Button Object", "Open Move Controller.\nA tool for making fine adjustments to object positions and rotations." },
			{ "Button Map", "Open Map Controller.\nA tool for moving and rotating the currently set Map.\nIt can change time of day if the map supports this feature.\nOnly works with maps added through the 'add -> Map' menu." },
			{ "Button Gimmick", "Toggle display of position gizmos for gimmicks.\nOnly works with gizmos with no object, and even\nthen not all gizmos are supported." },
			{ "Button Axis", "Toggle display of movement/rotation gizmo and\nselection circles if objects are set to 'Show all'.\nHotkey: Q (press W / E / R to switch modes)" },
			{ "Button Axis Trans", "Toggle display of translation gizmos\nin the movement/rotation gizmo.\nHotkey: J" },
			{ "Button Axis Center", "Toggle display of the origin point\nof the currently selected object.\nHotkey: K" },
			{ "Button Undo", "Undo last action." },
			{ "Button Redo", "Redo last undone action." }
		};

		public ToolbarControlAdapter(Button btnObject)
			: base(((Object)((Component)btnObject).gameObject).name.Replace("Button ", ""), TryGetTooltip(((Object)((Component)btnObject).gameObject).name), () => (Texture2D)null, (BaseUnityPlugin)(object)KoikatuAPI.Instance)
		{
			//IL_0083: Unknown result type (might be due to invalid IL or missing references)
			//IL_008d: Expected O, but got Unknown
			base.ButtonObject = btnObject;
			base.RectTransform = (RectTransform)((Component)btnObject).transform;
			base.DesiredPosition = GetActualPosition();
			base.Interactable.OnNext(((Selectable)btnObject).interactable);
			ObservableExtensions.Subscribe<bool>((IObservable<bool>)base.Interactable, (Action<bool>)delegate(bool b)
			{
				((Selectable)btnObject).interactable = b;
			});
			base.Visible.OnNext(((Component)btnObject).gameObject.activeSelf);
			ObservableExtensions.Subscribe<bool>((IObservable<bool>)base.Visible, (Action<bool>)delegate(bool b)
			{
				if (((Component)btnObject).gameObject.activeSelf != b)
				{
					((Component)btnObject).gameObject.SetActive(b);
					ToolbarManager.RequestToolbarRelayout();
				}
			});
			DragHelper.SetUpDragging(this, ((Component)btnObject).gameObject);
		}

		private static string TryGetTooltip(string originalName)
		{
			_BaseGameTooltips.TryGetValue(originalName, out var value);
			return value;
		}

		/// <inheritdoc />
		protected internal override void CreateControl()
		{
		}

		/// <inheritdoc />
		public override void Dispose()
		{
		}
	}
	/// <summary>
	/// Toolbar button that acts as a toggle (on/off).
	/// </summary>
	public class SimpleToolbarToggle : SimpleToolbarButton
	{
		/// <summary>
		/// Observable value representing the toggle state.
		/// </summary>
		public BehaviorSubject<bool> Toggled { get; }

		/// <summary>
		/// Initializes a new instance of the <see cref="T:KKAPI.Studio.UI.Toolbars.SimpleToolbarToggle" /> class.
		/// </summary>
		/// <inheritdoc />
		/// <param name="initialValue">Initial toggle value.</param>
		/// <param name="onValueChanged">Action to invoke when value changes.</param>
		public SimpleToolbarToggle(string buttonID, string hoverText, Func<Texture2D> iconGetter, bool initialValue, BaseUnityPlugin owner, Action<bool> onValueChanged = null)
			: base(buttonID, hoverText, iconGetter, owner)
		{
			SimpleToolbarToggle simpleToolbarToggle = this;
			Toggled = new BehaviorSubject<bool>(initialValue);
			ObservableExtensions.Subscribe<bool>((IObservable<bool>)Toggled, (Action<bool>)delegate
			{
				simpleToolbarToggle.UpdateVisualState();
			});
			if (onValueChanged == null)
			{
				return;
			}
			bool firstSkipped = false;
			ObservableExtensions.Subscribe<bool>((IObservable<bool>)Toggled, (Action<bool>)delegate(bool b)
			{
				if (firstSkipped)
				{
					onValueChanged(b);
				}
				else
				{
					firstSkipped = true;
				}
			});
		}

		/// <inheritdoc />
		protected internal override void CreateControl()
		{
			if (Object.op_Implicit((Object)(object)base.ButtonObject))
			{
				return;
			}
			base.CreateControl();
			ObservableExtensions.Subscribe<InputButton>((IObservable<InputButton>)base.OnClicked, (Action<InputButton>)delegate(InputButton button)
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				if ((int)button == 0)
				{
					Toggled.OnNext(!Toggled.Value);
				}
			});
			UpdateVisualState();
		}

		private void UpdateVisualState()
		{
			//IL_003f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Unknown result type (might be due to invalid IL or missing references)
			if (base.IsDisposed)
			{
				throw new ObjectDisposedException("SimpleToolbarToggle");
			}
			Button buttonObject = base.ButtonObject;
			if (Object.op_Implicit((Object)(object)buttonObject))
			{
				Image image = ((Selectable)buttonObject).image;
				((Graphic)image).color = (Toggled.Value ? Color.green : Color.white);
			}
		}

		/// <inheritdoc />
		public override void Dispose()
		{
			base.Dispose();
			Toggled?.Dispose();
		}
	}
	/// <summary>
	/// Represents the position of a toolbar in a grid layout, defined by its row and column indices.
	/// </summary>
	public readonly struct ToolbarPosition : IEquatable<ToolbarPosition>
	{
		/// <summary>
		/// Vertical position (row index).
		/// </summary>
		public readonly int Row;

		/// <summary>
		/// Horizontal position (column index).
		/// </summary>
		public readonly int Column;

		/// <summary>
		/// Initializes a new instance of the <see cref="T:KKAPI.Studio.UI.Toolbars.ToolbarPosition" /> class with the specified row and column.
		/// </summary>
		public ToolbarPosition(int row, int column)
		{
			Row = row;
			Column = column;
		}

		/// <inheritdoc />
		public bool Equals(ToolbarPosition other)
		{
			if (Row == other.Row)
			{
				return Column == other.Column;
			}
			return false;
		}

		/// <inheritdoc />
		public override bool Equals(object obj)
		{
			if (obj is ToolbarPosition other)
			{
				return Equals(other);
			}
			return false;
		}

		/// <inheritdoc />
		public override int GetHashCode()
		{
			return (Row * 397) ^ Column;
		}
	}
}
namespace KKAPI.Studio.SaveLoad
{
	/// <summary>
	/// Arguments used in object deleted events
	/// </summary>
	/// <inheritdoc />
	public sealed class ObjectDeletedEventArgs : EventArgs
	{
		/// <summary>
		/// Object deleted by the event
		/// </summary>
		public ObjectCtrlInfo DeletedObject { get; }

		/// <inheritdoc />
		/// <param name="deletedObject">Object being deleted</param>
		public ObjectDeletedEventArgs(ObjectCtrlInfo deletedObject)
		{
			DeletedObject = deletedObject;
		}
	}
	/// <summary>
	/// Arguments used in objects copied events
	/// </summary>
	/// <inheritdoc />
	public sealed class ObjectsCopiedEventArgs : EventArgs
	{
		/// <summary>
		/// Objects copied by the event and their original IDs
		/// </summary>
		public KKAPI.Utilities.ReadOnlyDictionary<int, ObjectCtrlInfo> LoadedObjects { get; }

		/// <inheritdoc />
		/// <param name="loadedObjects">Objects copied by the event</param>
		public ObjectsCopiedEventArgs(KKAPI.Utilities.ReadOnlyDictionary<int, ObjectCtrlInfo> loadedObjects)
		{
			LoadedObjects = loadedObjects;
		}
	}
	/// <summary>
	/// Arguments used in object deleted events
	/// </summary>
	/// <inheritdoc />
	public sealed class ObjectsSelectedEventArgs : EventArgs
	{
		/// <summary>
		/// Object modified by the event
		/// </summary>
		public List<ObjectCtrlInfo> SelectedObjects { get; }

		/// <inheritdoc />
		/// <param name="selectedObjects">Objects being selected</param>
		public ObjectsSelectedEventArgs(List<ObjectCtrlInfo> selectedObjects)
		{
			SelectedObjects = selectedObjects;
		}
	}
	/// <summary>
	/// Arguments used in object deleted events
	/// </summary>
	/// <inheritdoc />
	public sealed class ObjectVisibilityToggledEventArgs : EventArgs
	{
		/// <summary>
		/// Object being toggled
		/// </summary>
		public ObjectCtrlInfo ToggledObject { get; }

		/// <summary>
		/// Visibility of the object
		/// </summary>
		public bool Visible { get; }

		/// <inheritdoc />
		/// <param name="toggledObject">Object being toggled</param>
		/// <param name="visible">Visibility of the object</param>
		public ObjectVisibilityToggledEventArgs(ObjectCtrlInfo toggledObject, bool visible)
		{
			ToggledObject = toggledObject;
			Visible = visible;
		}
	}
	/// <summary>
	/// Base type for custom scene/studio extensions.
	/// It provides many useful methods that abstract away the nasty hooks needed to figure out when
	/// a scene is loaded or imported, or how to save and load your custom data to the scene file.
	///
	/// This controller is a MonoBehaviour that is created upon registration in <see cref="M:KKAPI.Studio.SaveLoad.StudioSaveLoadApi.RegisterExtraBehaviour``1(System.String)" />. 
	/// The controller is created only once. If it's created too late it might miss some scene load events.
	/// It's recommended to register controllers in your Start method.
	/// </summary>
	public abstract class SceneCustomFunctionController : MonoBehaviour
	{
		/// <summary>
		/// ID used for extended data by this controller. It's set when registering the controller
		/// with <see cref="M:KKAPI.Studio.SaveLoad.StudioSaveLoadApi.RegisterExtraBehaviour``1(System.String)" />
		/// </summary>
		public string ExtendedDataId { get; internal set; }

		/// <summary>
		/// Fired when a scene is successfully changed, either by loading, importing or resetting.
		/// </summary>
		/// <param name="operation">Operation that caused this event</param>
		/// <param name="loadedItems">A dictionary of items loaded by this operation and their original IDs.
		/// The IDs are identical to the IDs at the time of saving the scene, even during import.
		/// Warning: The IDs here might not be the same as IDs of the objects in the scene!
		/// To get current scene ID of the object call <see cref="M:KKAPI.Studio.StudioObjectExtensions.GetSceneId(Studio.ObjectCtrlInfo)" /></param>
		protected internal abstract void OnSceneLoad(SceneOperationKind operation, KKAPI.Utilities.ReadOnlyDictionary<int, ObjectCtrlInfo> loadedItems);

		/// <summary>
		/// Fired when a scene is about to be saved and any exteneded data needs to be written.
		/// </summary>
		protected internal abstract void OnSceneSave();

		/// <summary>
		/// Fired when objects are copied.
		/// </summary>
		/// <param name="copiedItems">A dictionary of items loaded by this operation and their original IDs.
		/// The IDs match the original object in the scene.
		/// To get current scene ID of the object call <see cref="M:KKAPI.Studio.StudioObjectExtensions.GetSceneId(Studio.ObjectCtrlInfo)" /></param>
		protected internal virtual void OnObjectsCopied(KKAPI.Utilities.ReadOnlyDictionary<int, ObjectCtrlInfo> copiedItems)
		{
		}

		/// <summary>
		/// Fired when objects are deleted.
		/// </summary>
		/// <param name="objectCtrlInfo">ObjectCtrlInfo associated with the item being deleted</param>
		protected internal virtual void OnObjectDeleted(ObjectCtrlInfo objectCtrlInfo)
		{
		}

		/// <summary>
		/// Fired when objects have their visibility toggled.
		/// </summary>
		/// <param name="objectCtrlInfo">ObjectCtrlInfo associated with the item being toggled</param>
		/// <param name="visible">Visibility of the object</param>
		protected internal virtual void OnObjectVisibilityToggled(ObjectCtrlInfo objectCtrlInfo, bool visible)
		{
		}

		/// <summary>
		/// Fired when objects are selected.
		/// </summary>
		/// <param name="objectCtrlInfo">ObjectCtrlInfo associated with the item being selected</param>
		protected internal virtual void OnObjectsSelected(List<ObjectCtrlInfo> objectCtrlInfo)
		{
		}

		/// <summary>
		/// Get extended data of the last loaded scene by using the ID you specified when registering this controller.
		/// </summary>
		public PluginData GetExtendedData()
		{
			if (ExtendedDataId == null)
			{
				throw new ArgumentException("ExtendedDataId");
			}
			return ExtendedSave.GetSceneExtendedDataById(ExtendedDataId);
		}

		/// <summary>
		/// Save your custom data to the scene under the ID you specified when registering this controller.
		/// </summary>
		/// <param name="data">Your custom data to be written to the scene. Can be null to remove the data.</param>
		public void SetExtendedData(PluginData data)
		{
			if (ExtendedDataId == null)
			{
				throw new ArgumentException("ExtendedDataId");
			}
			ExtendedSave.SetSceneExtendedDataById(ExtendedDataId, data);
		}

		/// <summary>
		/// Get the instance of the Studio game manager object.
		/// </summary>
		public Studio GetStudio()
		{
			return Singleton<Studio>.Instance;
		}
	}
	/// <summary>
	/// Arguments used in scene loaded/imported events
	/// </summary>
	/// <inheritdoc />
	public sealed class SceneLoadEventArgs : EventArgs
	{
		/// <summary>
		/// Operation that caused the event
		/// </summary>
		public SceneOperationKind Operation { get; }

		/// <summary>
		/// Objects loaded by the event and their original IDs (from the time the scene was saved)
		/// </summary>
		public KKAPI.Utilities.ReadOnlyDictionary<int, ObjectCtrlInfo> LoadedObjects { get; }

		/// <inheritdoc />
		/// <param name="operation">Operation that caused the event</param>
		/// <param name="loadedObjects">Objects loaded by the event</param>
		public SceneLoadEventArgs(SceneOperationKind operation, KKAPI.Utilities.ReadOnlyDictionary<int, ObjectCtrlInfo> loadedObjects)
		{
			Operation = operation;
			LoadedObjects = loadedObjects;
		}
	}
	/// <summary>
	/// Scene load/change operations
	/// </summary>
	public enum SceneOperationKind
	{
		/// <summary>
		/// Scene is being loaded and will replace what's currently loaded.
		/// </summary>
		Load,
		/// <summary>
		/// Scene is being loaded and will be added to what's currently loaded. 
		/// <remarks>IDs in the scene will be different from the IDs in the file of the scene being imported, 
		/// use <see cref="T:KKAPI.Studio.SaveLoad.SceneCustomFunctionController" /> to get IDs from the scene file.</remarks>
		/// </summary>
		Import,
		/// <summary>
		/// Scene is being cleared of all state (by default, only user clicking the "Reset" button can trigger this).
		/// This is not triggered when studio starts.
		/// </summary>
		Clear
	}
	/// <summary>
	/// Provides API for loading and saving scenes, as well as a convenient way for registering custom studio functions.
	/// </summary>
	public static class StudioSaveLoadApi
	{
		private static class Hooks
		{
			[Serializable]
			[CompilerGenerated]
			private sealed class <>c
			{
				public static readonly <>c <>9 = new <>c();

				public static SceneEventHandler <>9__3_0;

				public static SceneEventHandler <>9__3_1;

				internal void <SetupHooks>b__3_0(string path)
				{
					_loadOrImportSuccess = true;
				}

				internal void <SetupHooks>b__3_1(string path)
				{
					_loadOrImportSuccess = true;
				}
			}

			/// <summary>
			/// A lookup for original dicKey IDs. It is generated on scene import, and only useful then.
			/// Key is the new ID in the scene (needs to be used currently), while Value is the old ID
			/// in the save file (same as at the time scene was saved).
			/// </summary>
			public static readonly Dictionary<int, int> ImportDictionary = new Dictionary<int, int>();

			private static bool _loadOrImportSuccess;

			private static int _newIndex;

			private static bool _selectingMultipleTreeNodes;

			public static void SetupHooks()
			{
				//IL_0025: Unknown result type (might be due to invalid IL or missing references)
				//IL_002a: Unknown result type (might be due to invalid IL or missing references)
				//IL_0030: Expected O, but got Unknown
				//IL_0049: Unknown result type (might be due to invalid IL or missing references)
				//IL_004e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0054: Expected O, but got Unknown
				Harmony.CreateAndPatchAll(typeof(Hooks), (string)null);
				object obj = <>c.<>9__3_0;
				if (obj == null)
				{
					SceneEventHandler val = delegate
					{
						_loadOrImportSuccess = true;
					};
					<>c.<>9__3_0 = val;
					obj = (object)val;
				}
				ExtendedSave.SceneBeingImported += (SceneEventHandler)obj;
				object obj2 = <>c.<>9__3_1;
				if (obj2 == null)
				{
					SceneEventHandler val2 = delegate
					{
						_loadOrImportSuccess = true;
					};
					<>c.<>9__3_1 = val2;
					obj2 = (object)val2;
				}
				ExtendedSave.SceneBeingLoaded += (SceneEventHandler)obj2;
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Studio), "GetNewIndex")]
			public static void GetNewIndex(int __result)
			{
				_newIndex = __result;
			}

			/// <summary>
			/// The original code reads the dicKey of an object on import and does nothing with it. Capture that variable and use it to
			/// construct an import dictionary.
			/// GetNewIndex is called before this and will be used to get the dicKey used in the scene.
			/// </summary>
			[HarmonyTranspiler]
			[HarmonyPatch(typeof(ObjectInfo), "Load")]
			public static IEnumerable<CodeInstruction> ObjectInfoLoadTranspiler(IEnumerable<CodeInstruction> instructions)
			{
				foreach (CodeInstruction instruction in instructions)
				{
					if (instruction.opcode == OpCodes.Pop)
					{
						instruction.opcode = OpCodes.Call;
						instruction.operand = typeof(Hooks).GetMethod("SetImportDictionary", AccessTools.all);
					}
					yield return instruction;
				}
			}

			private static void SetImportDictionary(int originalDicKey)
			{
				ImportDictionary[_newIndex] = originalDicKey;
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(Studio), "InitScene")]
			public static void InitScenePrefix()
			{
				ImportDictionary.Clear();
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Studio), "InitScene")]
			public static void InitScenePostfix()
			{
				if (!LoadInProgress && !ImportInProgress)
				{
					SceneLoadComplete(SceneOperationKind.Clear);
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Studio), "ImportScene")]
			public static void ImportScenePostfix()
			{
				SceneLoadComplete(SceneOperationKind.Import);
				ImportDictionary.Clear();
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(Studio), "ImportScene")]
			public static void ImportScenePrefix()
			{
				ImportDictionary.Clear();
				ImportInProgress = true;
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Studio), "LoadSceneCoroutine")]
			public static void LoadSceneCoroutinePostfix(ref IEnumerator __result)
			{
				IEnumerator enumerator = __result;
				__result = new IEnumerator[2]
				{
					enumerator,
					LoadCoPostfixCo()
				}.GetEnumerator();
			}

			private static IEnumerator LoadCoPostfixCo()
			{
				SceneLoadComplete(SceneOperationKind.Load);
				yield break;
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(Studio), "LoadSceneCoroutine")]
			public static void LoadSceneCoroutinePrefix()
			{
				ImportDictionary.Clear();
				LoadInProgress = true;
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Studio), "LoadScene")]
			public static void LoadScenePostfix()
			{
				SceneLoadComplete(SceneOperationKind.Load);
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(Studio), "LoadScene")]
			public static void LoadScenePrefix()
			{
				ImportDictionary.Clear();
				LoadInProgress = true;
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Studio), "Duplicate")]
			public static void DuplicatePostfix()
			{
				OnObjectsBeingCopied();
				ImportDictionary.Clear();
			}

			private static void SceneLoadComplete(SceneOperationKind operation)
			{
				LoadInProgress = false;
				ImportInProgress = false;
				if (_loadOrImportSuccess || operation == SceneOperationKind.Clear)
				{
					_loadOrImportSuccess = false;
					OnSceneBeingLoaded(operation);
				}
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(OCIItem), "OnDelete")]
			[HarmonyPatch(typeof(OCIChar), "OnDelete")]
			[HarmonyPatch(typeof(OCIFolder), "OnDelete")]
			[HarmonyPatch(typeof(OCILight), "OnDelete")]
			[HarmonyPatch(typeof(OCICamera), "OnDelete")]
			[HarmonyPatch(typeof(OCIRoute), "OnDelete")]
			private static void OCI_OnDelete(ObjectCtrlInfo __instance)
			{
				OnObjectBeingDeleted(__instance);
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(OCIItem), "OnVisible")]
			[HarmonyPatch(typeof(OCIChar), "OnVisible")]
			[HarmonyPatch(typeof(OCIFolder), "OnVisible")]
			[HarmonyPatch(typeof(OCILight), "OnVisible")]
			[HarmonyPatch(typeof(OCICamera), "OnVisible")]
			[HarmonyPatch(typeof(OCIRoute), "OnVisible")]
			private static void OCI_OnVisible(ObjectCtrlInfo __instance, bool _visible)
			{
				OnObjectVisibilityToggled(__instance, _visible);
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(TreeNodeCtrl), "SelectSingle")]
			private static void TreeNodeCtrl_SelectSingle(TreeNodeObject _node)
			{
				if (!_selectingMultipleTreeNodes)
				{
					ObjectCtrlInfo ctrlInfo = Studio.GetCtrlInfo(_node);
					if (ctrlInfo != null)
					{
						OnObjectsSelected(new List<ObjectCtrlInfo> { ctrlInfo });
					}
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(TreeNodeCtrl), "SelectMultiple", new Type[]
			{
				typeof(TreeNodeObject),
				typeof(TreeNodeObject)
			})]
			private static void TreeNodeCtrl_SelectMultiple()
			{
				List<ObjectCtrlInfo> list = new List<ObjectCtrlInfo>();
				TreeNodeObject[] selectNodes = Singleton<Studio>.Instance.treeNodeCtrl.selectNodes;
				foreach (TreeNodeObject val in selectNodes)
				{
					list.Add(Studio.GetCtrlInfo(val));
				}
				OnObjectsSelected(list);
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(TreeNodeCtrl), "SelectMultiple", new Type[] { typeof(TreeNodeObject[]) })]
			private static void TreeNodeCtrl_SelectMultiple2Prefix()
			{
				_selectingMultipleTreeNodes = true;
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(TreeNodeCtrl), "SelectMultiple", new Type[] { typeof(TreeNodeObject[]) })]
			private static void TreeNodeCtrl_SelectMultiple2Postfix()
			{
				TreeNodeCtrl_SelectMultiple();
				_selectingMultipleTreeNodes = false;
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(TreeNodeCtrl), "SetSelectNode")]
			private static void TreeNodeCtrl_SetSelectNode()
			{
				if (Input.GetKey((KeyCode)306) || Input.GetKey((KeyCode)305))
				{
					List<ObjectCtrlInfo> list = new List<ObjectCtrlInfo>();
					TreeNodeObject[] selectNodes = Singleton<Studio>.Instance.treeNodeCtrl.selectNodes;
					foreach (TreeNodeObject val in selectNodes)
					{
						list.Add(Studio.GetCtrlInfo(val));
					}
					OnObjectsSelected(list);
				}
			}
		}

		[Serializable]
		[CompilerGenerated]
		private sealed class <>c
		{
			public static readonly <>c <>9 = new <>c();

			public static SceneEventHandler <>9__0_0;

			public static Action<EventHandler> <>9__4_0;

			public static Func<KeyValuePair<int, ObjectCtrlInfo>, int> <>9__10_0;

			public static Func<KeyValuePair<int, int>, int> <>9__10_1;

			public static Func<KeyValuePair<int, ObjectCtrlInfo>, KeyValuePair<int, int>, <>f__AnonymousType0<int, ObjectCtrlInfo>> <>9__10_2;

			public static Func<<>f__AnonymousType0<int, ObjectCtrlInfo>, int> <>9__10_3;

			public static Func<<>f__AnonymousType0<int, ObjectCtrlInfo>, ObjectCtrlInfo> <>9__10_4;

			internal void <Init>b__0_0(string path)
			{
				OnSceneBeingSaved();
			}

			internal void <OnSceneBeingSaved>b__4_0(EventHandler handler)
			{
				handler(KoikatuAPI.Instance, EventArgs.Empty);
			}

			internal int <GetLoadedObjects>b__10_0(KeyValuePair<int, ObjectCtrlInfo> pair)
			{
				return pair.Key;
			}

			internal int <GetLoadedObjects>b__10_1(KeyValuePair<int, int> pair)
			{
				return pair.Key;
			}

			internal <>f__AnonymousType0<int, ObjectCtrlInfo> <GetLoadedObjects>b__10_2(KeyValuePair<int, ObjectCtrlInfo> current, KeyValuePair<int, int> idLookup)
			{
				return new
				{
					originalId = idLookup.Value,
					obj = current.Value
				};
			}

			internal int <GetLoadedObjects>b__10_3(<>f__AnonymousType0<int, ObjectCtrlInfo> x)
			{
				return x.originalId;
			}

			internal ObjectCtrlInfo <GetLoadedObjects>b__10_4(<>f__AnonymousType0<int, ObjectCtrlInfo> x)
			{
				return x.obj;
			}
		}

		private static GameObject _functionControllerContainer;

		private static readonly Dictionary<SceneCustomFunctionController, string> _registeredHandlers = new Dictionary<SceneCustomFunctionController, string>();

		/// <summary>
		/// A scene is currently being imported
		/// </summary>
		public static bool ImportInProgress { get; private set; }

		/// <summary>
		/// A scene is currently being loaded (not imported or cleared)
		/// </summary>
		public static bool LoadInProgress { get; private set; }

		/// <summary>
		/// Fired right after a scene is succesfully imported, loaded or cleared. 
		/// Runs immediately after all <see cref="T:KKAPI.Studio.SaveLoad.SceneCustomFunctionController" /> objects trigger their events.
		/// </summary>
		public static event EventHandler<SceneLoadEventArgs> SceneLoad;

		/// <summary>
		/// Fired right before a scene is saved to file. 
		/// Runs immediately after all <see cref="T:KKAPI.Studio.SaveLoad.SceneCustomFunctionController" /> objects trigger their events.
		/// </summary>
		public static event EventHandler SceneSave;

		/// <summary>
		/// Fired when objects in the scene are copied
		/// </summary>
		public static event EventHandler<ObjectsCopiedEventArgs> ObjectsCopied;

		/// <summary>
		/// Fired when an object in the scene is being deleted
		/// </summary>
		public static event EventHandler<ObjectDeletedEventArgs> ObjectDeleted;

		/// <summary>
		/// Fired when an object in the scene had its visibility toggled
		/// </summary>
		public static event EventHandler<ObjectVisibilityToggledEventArgs> ObjectVisibilityToggled;

		/// <summary>
		/// Fired when an object in the scene is selected
		/// </summary>
		public static event EventHandler<ObjectsSelectedEventArgs> ObjectsSelected;

		internal static void Init()
		{
			//IL_002e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Expected O, but got Unknown
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Expected O, but got Unknown
			Hooks.SetupHooks();
			object obj = <>c.<>9__0_0;
			if (obj == null)
			{
				SceneEventHandler val = delegate
				{
					OnSceneBeingSaved();
				};
				<>c.<>9__0_0 = val;
				obj = (object)val;
			}
			ExtendedSave.SceneBeingSaved += (SceneEventHandler)obj;
			_functionControllerContainer = new GameObject("SceneCustomFunctionController Zoo");
			_functionControllerContainer.transform.SetParent(Chainloader.ManagerObject.transform, false);
			if (KoikatuAPI.EnableDebugLogging)
			{
				RegisterExtraBehaviour<TestSceneFunctionController>(null);
			}
		}

		/// <summary>
		/// Register new functionality that will be added to studio. Offers easy API for saving and loading extended data.
		/// All necessary hooking and event subscribing is done for you. Importing scenes is also handled for you.
		/// All you have to do is create a type that inherits from <see cref="T:KKAPI.Studio.SaveLoad.SceneCustomFunctionController" />&gt;
		/// (don't make instances, the API will make them for you). Warning: The custom controller is immediately
		/// created when it's registered, but its OnSceneLoad method is not called until a scene actually loads.
		/// This might mean that if the registration happens too late you will potentially miss some load events. 
		/// </summary>
		/// <typeparam name="T">Type with your custom logic to add to a character</typeparam>
		/// <param name="extendedDataId">Extended data ID used by this behaviour. Set to null if not used.</param>
		public static void RegisterExtraBehaviour<T>(string extendedDataId) where T : SceneCustomFunctionController, new()
		{
			if ((Object)(object)_functionControllerContainer != (Object)null)
			{
				T val = _functionControllerContainer.AddComponent<T>();
				val.ExtendedDataId = extendedDataId;
				_registeredHandlers.Add(val, extendedDataId);
			}
		}

		private static void OnSceneBeingSaved()
		{
			ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
			eventLogger.Begin("OnSceneBeingSaved", null);
			foreach (KeyValuePair<SceneCustomFunctionController, string> registeredHandler in _registeredHandlers)
			{
				eventLogger.PluginStart();
				try
				{
					registeredHandler.Key.OnSceneSave();
				}
				catch (Exception ex)
				{
					KoikatuAPI.Logger.LogError((object)ex);
				}
				eventLogger.PluginEnd((MonoBehaviour)(object)registeredHandler.Key);
			}
			StudioSaveLoadApi.SceneSave.SafeInvokeWithLogging(delegate(EventHandler handler)
			{
				handler(KoikatuAPI.Instance, EventArgs.Empty);
			}, "SceneSave", eventLogger);
			eventLogger.End();
		}

		private static void OnSceneBeingLoaded(SceneOperationKind operation)
		{
			ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
			eventLogger.Begin("OnSceneBeingLoaded", operation.ToString());
			KKAPI.Utilities.ReadOnlyDictionary<int, ObjectCtrlInfo> readOnlyDictionary = GetLoadedObjects(operation).ToReadOnlyDictionary();
			foreach (KeyValuePair<SceneCustomFunctionController, string> registeredHandler in _registeredHandlers)
			{
				eventLogger.PluginStart();
				try
				{
					registeredHandler.Key.OnSceneLoad(operation, readOnlyDictionary);
				}
				catch (Exception ex)
				{
					KoikatuAPI.Logger.LogError((object)ex);
				}
				eventLogger.PluginEnd((MonoBehaviour)(object)registeredHandler.Key);
			}
			SceneLoadEventArgs args = new SceneLoadEventArgs(operation, readOnlyDictionary);
			StudioSaveLoadApi.SceneLoad.SafeInvokeWithLogging(delegate(EventHandler<SceneLoadEventArgs> handler)
			{
				handler(KoikatuAPI.Instance, args);
			}, "SceneLoad", eventLogger);
			eventLogger.End();
		}

		private static void OnObjectsBeingCopied()
		{
			ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
			eventLogger.Begin("OnObjectsBeingCopied", null);
			KKAPI.Utilities.ReadOnlyDictionary<int, ObjectCtrlInfo> readOnlyDictionary = GetLoadedObjects(SceneOperationKind.Import).ToReadOnlyDictionary();
			foreach (KeyValuePair<SceneCustomFunctionController, string> registeredHandler in _registeredHandlers)
			{
				eventLogger.PluginStart();
				try
				{
					registeredHandler.Key.OnObjectsCopied(readOnlyDictionary);
				}
				catch (Exception ex)
				{
					KoikatuAPI.Logger.LogError((object)ex);
				}
				eventLogger.PluginEnd((MonoBehaviour)(object)registeredHandler.Key);
			}
			ObjectsCopiedEventArgs args = new ObjectsCopiedEventArgs(readOnlyDictionary);
			StudioSaveLoadApi.ObjectsCopied.SafeInvokeWithLogging(delegate(EventHandler<ObjectsCopiedEventArgs> handler)
			{
				handler(KoikatuAPI.Instance, args);
			}, "ObjectsCopied", eventLogger);
			eventLogger.End();
		}

		private static void OnObjectBeingDeleted(ObjectCtrlInfo objectCtrlInfo)
		{
			ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
			object targetName;
			if (objectCtrlInfo == null)
			{
				targetName = null;
			}
			else
			{
				TreeNodeObject treeNodeObject = objectCtrlInfo.treeNodeObject;
				targetName = ((treeNodeObject != null) ? treeNodeObject.textName : null);
			}
			eventLogger.Begin("OnObjectBeingDeleted", (string)targetName);
			foreach (KeyValuePair<SceneCustomFunctionController, string> registeredHandler in _registeredHandlers)
			{
				eventLogger.PluginStart();
				try
				{
					registeredHandler.Key.OnObjectDeleted(objectCtrlInfo);
				}
				catch (Exception ex)
				{
					KoikatuAPI.Logger.LogError((object)ex);
				}
				eventLogger.PluginEnd((MonoBehaviour)(object)registeredHandler.Key);
			}
			ObjectDeletedEventArgs args = new ObjectDeletedEventArgs(objectCtrlInfo);
			StudioSaveLoadApi.ObjectDeleted.SafeInvokeWithLogging(delegate(EventHandler<ObjectDeletedEventArgs> handler)
			{
				handler(KoikatuAPI.Instance, args);
			}, "ObjectDeleted", eventLogger);
			eventLogger.End();
		}

		private static void OnObjectVisibilityToggled(ObjectCtrlInfo objectCtrlInfo, bool visible)
		{
			ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
			object targetName;
			if (objectCtrlInfo == null)
			{
				targetName = null;
			}
			else
			{
				TreeNodeObject treeNodeObject = objectCtrlInfo.treeNodeObject;
				targetName = ((treeNodeObject != null) ? treeNodeObject.textName : null);
			}
			eventLogger.Begin("OnObjectVisibilityToggled", (string)targetName);
			foreach (KeyValuePair<SceneCustomFunctionController, string> registeredHandler in _registeredHandlers)
			{
				eventLogger.PluginStart();
				try
				{
					registeredHandler.Key.OnObjectVisibilityToggled(objectCtrlInfo, visible);
				}
				catch (Exception ex)
				{
					KoikatuAPI.Logger.LogError((object)ex);
				}
				eventLogger.PluginEnd((MonoBehaviour)(object)registeredHandler.Key);
			}
			ObjectVisibilityToggledEventArgs args = new ObjectVisibilityToggledEventArgs(objectCtrlInfo, visible);
			StudioSaveLoadApi.ObjectVisibilityToggled.SafeInvokeWithLogging(delegate(EventHandler<ObjectVisibilityToggledEventArgs> handler)
			{
				handler(KoikatuAPI.Instance, args);
			}, "ObjectVisibilityToggled", eventLogger);
			eventLogger.End();
		}

		private static void OnObjectsSelected(List<ObjectCtrlInfo> objectCtrlInfos)
		{
			ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
			eventLogger.Begin("OnObjectsSelected", null);
			foreach (KeyValuePair<SceneCustomFunctionController, string> registeredHandler in _registeredHandlers)
			{
				eventLogger.PluginStart();
				try
				{
					registeredHandler.Key.OnObjectsSelected(objectCtrlInfos);
				}
				catch (Exception ex)
				{
					KoikatuAPI.Logger.LogError((object)ex);
				}
				eventLogger.PluginEnd((MonoBehaviour)(object)registeredHandler.Key);
			}
			ObjectsSelectedEventArgs args = new ObjectsSelectedEventArgs(objectCtrlInfos);
			StudioSaveLoadApi.ObjectsSelected.SafeInvokeWithLogging(delegate(EventHandler<ObjectsSelectedEventArgs> handler)
			{
				handler(KoikatuAPI.Instance, args);
			}, "ObjectsSelected", eventLogger);
			eventLogger.End();
		}

		private static Dictionary<int, ObjectCtrlInfo> GetLoadedObjects(SceneOperationKind operation)
		{
			return operation switch
			{
				SceneOperationKind.Load => Singleton<Studio>.Instance.dicObjectCtrl, 
				SceneOperationKind.Import => Singleton<Studio>.Instance.dicObjectCtrl.Join(Hooks.ImportDictionary, (KeyValuePair<int, ObjectCtrlInfo> pair) => pair.Key, (KeyValuePair<int, int> pair) => pair.Key, (KeyValuePair<int, ObjectCtrlInfo> current, KeyValuePair<int, int> idLookup) => new
				{
					originalId = idLookup.Value,
					obj = current.Value
				}).ToDictionary(x => x.originalId, x => x.obj), 
				SceneOperationKind.Clear => new Dictionary<int, ObjectCtrlInfo>(), 
				_ => throw new ArgumentOutOfRangeException("operation", operation, null), 
			};
		}
	}
	internal class TestSceneFunctionController : SceneCustomFunctionController
	{
		protected internal override void OnSceneLoad(SceneOperationKind operation, KKAPI.Utilities.ReadOnlyDictionary<int, ObjectCtrlInfo> loadedItems)
		{
			KoikatuAPI.Logger.Log((LogLevel)12, (object)$"OnSceneLoad {operation} - {loadedItems.Count}");
		}

		protected internal override void OnSceneSave()
		{
			KoikatuAPI.Logger.Log((LogLevel)12, (object)"OnSceneSave");
		}

		protected internal override void OnObjectsCopied(KKAPI.Utilities.ReadOnlyDictionary<int, ObjectCtrlInfo> copiedItems)
		{
			KoikatuAPI.Logger.Log((LogLevel)12, (object)"OnObjectsCopied");
		}
	}
}
namespace KKAPI.Utilities
{
	/// <summary>
	/// Context menu that can be opened at mouse or screen position.
	/// <example>
	/// To open a right-click context menu when clicking on a Button object, add a click handler and check
	/// if right mouse button was used (e.g. with the help of `.OnPointerClickAsObservable()`) and then call
	/// `GlobalContextMenu.Show("Title", GlobalContextMenu.Entry.Create(...), More entries...)`.
	///
	/// If you are using IMGUI, you can do:
	/// ```
	/// if(GUI/GUILayout.Button(...))
	/// {
	///     if(IMGUIUtils.IsMouseRightClick())
	///         GlobalContextMenu.Show(...);
	///     else
	///         // Left click
	/// }
	/// ```
	/// </example>
	/// </summary>
	public static class GlobalContextMenu
	{
		/// <summary>
		/// A single entry in the context menu.
		/// </summary>
		public readonly struct Entry
		{
			/// <summary>
			/// Specifies the possible states of a context menu entry.
			/// </summary>
			public enum EntryState
			{
				/// <summary>
				/// Menu item is visible and can be interacted with.
				/// </summary>
				Normal,
				/// <summary>
				/// Menu item is visible but cannot be interacted with. It is typically displayed in a grayed-out style to indicate its disabled state.
				/// </summary>
				Disabled,
				/// <summary>
				/// Menu item is hidden.
				/// </summary>
				Hidden
			}

			/// <summary>
			/// A list separator.
			/// </summary>
			public static readonly Entry Separator;

			private readonly Func<bool> _onGuiLayout;

			/// <summary>
			/// Create a new context menu entry.
			/// </summary>
			/// <param name="onGuiLayout">GUILayout code to draw the button. When it returns true the context menu is closed (e.g. after user clicks the button). Must not be null.</param>
			/// <exception cref="T:System.ArgumentNullException">Thrown if the onGuiLayout parameter is null.</exception>
			public static Entry Create(Func<bool> onGuiLayout)
			{
				if (onGuiLayout == null)
				{
					throw new ArgumentNullException("onGuiLayout");
				}
				return new Entry(onGuiLayout);
			}

			/// <summary>
			/// Create a new context menu entry.
			/// </summary>
			/// <param name="name">Name of the entry. Must not be null.</param>
			/// <param name="onClick">Action called when user left-clicks on this menu entry. If null, a label will be shown instead.</param>
			/// <param name="onCheckState">Callback that checks if this item is currently visible. If null, the button is always visible and active.</param>
			/// <exception cref="T:System.ArgumentNullException">Thrown if the name parameter is null.</exception>
			public static Entry Create(GUIContent name, Action onClick, Func<EntryState> onCheckState = null)
			{
				if (name == null)
				{
					throw new ArgumentNullException("name");
				}
				return new Entry(SimpleButton);
				bool SimpleButton()
				{
					bool enabled = GUI.enabled;
					if (onCheckState != null)
					{
						switch (onCheckState())
						{
						case EntryState.Disabled:
							GUI.enabled = false;
							break;
						case EntryState.Hidden:
							return false;
						default:
							throw new ArgumentOutOfRangeException();
						case EntryState.Normal:
							break;
						}
					}
					if (onClick == null)
					{
						GUILayout.Label(name, Array.Empty<GUILayoutOption>());
					}
					else if (GUILayout.Button(name, Array.Empty<GUILayoutOption>()) && !IMGUIUtils.IsMouseRightClick())
					{
						onClick();
						return true;
					}
					GUI.enabled = enabled;
					return false;
				}
			}

			internal Entry(Func<bool> onGuiLayout)
			{
				_onGuiLayout = onGuiLayout;
			}

			/// <summary>
			/// Determines whether the current instance represents a separator.
			/// </summary>
			public bool IsSeparator()
			{
				return _onGuiLayout == null;
			}

			/// <summary>
			/// Draw this menu entry. Handles user clicking on the entry too.
			/// </summary>
			public bool Draw()
			{
				if (_onGuiLayout == null)
				{
					GUILayout.Space(4f);
					return false;
				}
				return _onGuiLayout();
			}
		}

		private static string _title;

		private static Entry[] _contents;

		private static Rect _windowRect;

		private static int _windowId = 5739610;

		/// <summary>
		/// Is the menu currently visible. Use Show and Hide methods to change this.
		/// </summary>
		public static bool Enabled => _contents != null;

		/// <summary>
		/// Show context menu at the cursor's current screen position with the given title and menu entries.
		/// Any currently open context menu will be replaced by the new one.
		/// </summary>
		/// <param name="title">The title to display at the top of the context menu.</param>
		/// <param name="items">The collection of context menu entries to show.</param>
		/// <exception cref="T:System.ArgumentNullException">Thrown if the title or items parameter is null.</exception>
		public static void Show(string title, params Entry[] items)
		{
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			//IL_000a: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			Vector3 mousePosition = UnityInput.Current.mousePosition;
			Vector2 screenPoint = default(Vector2);
			((Vector2)(ref screenPoint))..ctor(mousePosition.x, (float)Screen.height - mousePosition.y);
			Show(screenPoint, title, items);
		}

		/// <summary>
		/// Displays a context menu window at the specified screen position with the given title and menu entries.
		/// Any currently open context menu will be replaced by the new one.
		/// </summary>
		/// <param name="screenPoint">The screen position where the context menu should appear.</param>
		/// <param name="title">The title to display at the top of the context menu.</param>
		/// <param name="items">The collection of context menu entries to show. Must not be null or empty.</param>
		/// <exception cref="T:System.ArgumentNullException">Thrown if the title or items parameter is null.</exception>
		public static void Show(Vector2 screenPoint, string title, params Entry[] items)
		{
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			//IL_003d: Unknown result type (might be due to invalid IL or missing references)
			//IL_004d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0052: Unknown result type (might be due to invalid IL or missing references)
			if (items == null)
			{
				throw new ArgumentNullException("items");
			}
			if (items.Length == 0)
			{
				throw new ArgumentException("Menu must have at least one entry", "items");
			}
			_title = title ?? throw new ArgumentNullException("title");
			_windowRect = new Rect(screenPoint.x, screenPoint.y, 100f, 100f);
			_contents = items;
			_windowId++;
		}

		/// <summary>
		/// Hide currently displayed context menu, if there is any.
		/// </summary>
		public static void Hide()
		{
			_contents = null;
			_title = null;
		}

		internal static void OnGUI()
		{
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_0052: Expected O, but got Unknown
			//IL_004d: Unknown result type (might be due to invalid IL or missing references)
			//IL_005b: Unknown result type (might be due to invalid IL or missing references)
			//IL_006a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0076: Unknown result type (might be due to invalid IL or missing references)
			//IL_008a: Expected O, but got Unknown
			//IL_0085: Unknown result type (might be due to invalid IL or missing references)
			//IL_008a: Unknown result type (might be due to invalid IL or missing references)
			//IL_008f: Unknown result type (might be due to invalid IL or missing references)
			if (!Enabled)
			{
				return;
			}
			int num = _windowId - 10;
			GUILayout.Window(num, new Rect(0f, 0f, (float)Screen.width, (float)Screen.height), new WindowFunction(DisableOnClickWindowFunc), string.Empty, GUI.skin.label, Array.Empty<GUILayoutOption>());
			if (Enabled)
			{
				IMGUIUtils.DrawSolidBox(_windowRect);
				_windowRect = GUILayout.Window(_windowId, _windowRect, new WindowFunction(DrawMenu), _title, Array.Empty<GUILayoutOption>());
				IMGUIUtils.EatInputInRect(_windowRect);
				GUI.BringWindowToFront(num);
				GUI.BringWindowToFront(_windowId);
				if (((Rect)(ref _windowRect)).xMax > (float)Screen.width)
				{
					((Rect)(ref _windowRect)).x = (float)Screen.width - ((Rect)(ref _windowRect)).width;
				}
				if (((Rect)(ref _windowRect)).yMax > (float)Screen.height)
				{
					((Rect)(ref _windowRect)).y = (float)Screen.height - ((Rect)(ref _windowRect)).height;
				}
			}
		}

		private static void DisableOnClickWindowFunc(int id)
		{
			if (GUILayout.Button(GUIContent.none, GUI.skin.label, (GUILayoutOption[])(object)new GUILayoutOption[2]
			{
				GUILayout.ExpandWidth(true),
				GUILayout.ExpandHeight(true)
			}))
			{
				Hide();
			}
		}

		private static void DrawMenu(int id)
		{
			if (_contents.Length == 0)
			{
				Hide();
				return;
			}
			GUILayout.BeginVertical(Array.Empty<GUILayoutOption>());
			Entry[] contents = _contents;
			foreach (Entry entry in contents)
			{
				if (entry.Draw())
				{
					Hide();
				}
			}
			GUILayout.EndVertical();
		}
	}
	/// <summary>
	/// Template class for handling texture saving.
	/// </summary>
	public abstract class TextureSaveHandlerBase
	{
		/// <summary>
		/// Where local textures should be saved
		/// </summary>
		public string LocalTexturePath;

		/// <summary>
		/// Prefix for locally saved texture files
		/// </summary>
		public readonly string LocalTexPrefix;

		/// <summary>
		/// Prefix for local identification data in PluginData
		/// </summary>
		public readonly string LocalTexSavePrefix;

		/// <summary>
		/// Prefix for deduped identification data in PluginData
		/// </summary>
		public readonly string DedupedTexSavePrefix;

		/// <summary>
		/// Postfix for deduped texture data in PluginData
		/// </summary>
		public readonly string DedupedTexSavePostfix;

		/// <summary>
		/// Name of folder within local texture folder where unused textures can be automatically placed
		/// </summary>
		public readonly string LocalTexUnusedFolder;

		private static readonly List<TextureSaveHandlerBase> auditPlugins = new List<TextureSaveHandlerBase>();

		private static readonly Dictionary<TextureSaveHandlerBase, string> auditPluginNames = new Dictionary<TextureSaveHandlerBase, string>();

		private static readonly Dictionary<TextureSaveHandlerBase, byte[]> auditPluginSearchBytes = new Dictionary<TextureSaveHandlerBase, byte[]>();

		private static int auditAllFiles = 0;

		private static int auditProcessedFiles = 0;

		private static int auditRunningThread = 0;

		private static readonly Dictionary<TextureSaveHandlerBase, Dictionary<string, string>> auditUnusedTextures = new Dictionary<TextureSaveHandlerBase, Dictionary<string, string>>();

		private static readonly Dictionary<TextureSaveHandlerBase, Dictionary<string, List<string>>> auditMissingTextures = new Dictionary<TextureSaveHandlerBase, Dictionary<string, List<string>>>();

		private static readonly Dictionary<TextureSaveHandlerBase, Dictionary<string, List<string>>> auditFoundHashToFiles = new Dictionary<TextureSaveHandlerBase, Dictionary<string, List<string>>>();

		private static readonly object auditLock = new object();

		private static bool auditShow = false;

		private static int auditNowPlugin = 0;

		private static Coroutine auditDoneCoroutine = null;

		private static Rect auditRect = default(Rect);

		private static Vector2 auditUnusedScroll = Vector2.zero;

		private static Vector2 auditMissingScroll = Vector2.zero;

		private static GUIStyle _auditLabel = null;

		private static GUIStyle _auditButton = null;

		private static GUIStyle _auditWindow = null;

		private static GUIStyle _auditBigText = null;

		private static GUIStyle _auditWarnButton = null;

		private static GUIStyle AuditLabel
		{
			get
			{
				//IL_0011: Unknown result type (might be due to invalid IL or missing references)
				//IL_0017: Expected O, but got Unknown
				//IL_004b: Unknown result type (might be due to invalid IL or missing references)
				//IL_0055: Expected O, but got Unknown
				if (_auditLabel == null)
				{
					GUIStyle val = new GUIStyle(GUI.skin.label);
					val.font = new Font(new string[1] { ((Object)GUI.skin.font).name }, Mathf.RoundToInt((float)GUI.skin.font.fontSize * 1.25f));
					_auditLabel = val;
				}
				return _auditLabel;
			}
		}

		private static GUIStyle AuditButton
		{
			get
			{
				//IL_0011: Unknown result type (might be due to invalid IL or missing references)
				//IL_0016: Unknown result type (might be due to invalid IL or missing references)
				//IL_002b: Expected O, but got Unknown
				if (_auditButton == null)
				{
					_auditButton = new GUIStyle(GUI.skin.button)
					{
						font = AuditLabel.font
					};
				}
				return _auditButton;
			}
		}

		private static GUIStyle AuditWindow
		{
			get
			{
				//IL_0011: Unknown result type (might be due to invalid IL or missing references)
				//IL_001b: Expected O, but got Unknown
				if (_auditWindow == null)
				{
					_auditWindow = new GUIStyle(IMGUIUtils.SolidBackgroundGuiSkin.window);
				}
				return _auditWindow;
			}
		}

		private static GUIStyle AuditBigText
		{
			get
			{
				//IL_000c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0012: Expected O, but got Unknown
				//IL_0046: Unknown result type (might be due to invalid IL or missing references)
				//IL_0050: Expected O, but got Unknown
				if (_auditBigText == null)
				{
					GUIStyle val = new GUIStyle(AuditLabel);
					val.font = new Font(new string[1] { ((Object)AuditLabel.font).name }, Mathf.RoundToInt((float)AuditLabel.font.fontSize * 1.5f));
					_auditBigText = val;
				}
				return _auditBigText;
			}
		}

		private static GUIStyle AuditWarnButton
		{
			get
			{
				//IL_000c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0011: Unknown result type (might be due to invalid IL or missing references)
				//IL_0026: Expected O, but got Unknown
				//IL_0046: Unknown result type (might be due to invalid IL or missing references)
				//IL_0056: Unknown result type (might be due to invalid IL or missing references)
				//IL_0066: Unknown result type (might be due to invalid IL or missing references)
				//IL_0076: Unknown result type (might be due to invalid IL or missing references)
				if (_auditWarnButton == null)
				{
					_auditWarnButton = new GUIStyle(AuditButton)
					{
						font = AuditButton.font
					};
					Color textColor = default(Color);
					((Color)(ref textColor))..ctor(1f, 0.25f, 0.2f);
					_auditWarnButton.normal.textColor = textColor;
					_auditWarnButton.active.textColor = textColor;
					_auditWarnButton.hover.textColor = textColor;
					_auditWarnButton.focused.textColor = textColor;
				}
				return _auditWarnButton;
			}
		}

		/// <summary>
		/// Create and initialise the Texture Handler
		/// </summary>
		/// <param name="localTexturePath">Where local textures should be saved</param>
		/// <param name="localTexPrefix">Prefix for locally saved texture files</param>
		/// <param name="localTexSavePrefix">Prefix for local identification data in PluginData</param>
		/// <param name="dedupedTexSavePrefix">Prefix for deduped identification data in PluginData</param>
		/// <param name="dedupedTexSavePostfix">Postfix for deduped texture data in PluginData</param>
		/// <param name="localTexUnusedFolder">Name of folder where unused textures can be automatically placed</param>
		public TextureSaveHandlerBase(string localTexturePath, string localTexPrefix, string localTexSavePrefix = "LOCAL_", string dedupedTexSavePrefix = "DEDUPED_", string dedupedTexSavePostfix = "_DATA", string localTexUnusedFolder = "_Unused")
		{
			LocalTexturePath = localTexturePath;
			LocalTexPrefix = localTexPrefix;
			LocalTexSavePrefix = localTexSavePrefix;
			DedupedTexSavePrefix = dedupedTexSavePrefix;
			DedupedTexSavePostfix = dedupedTexSavePostfix;
			LocalTexUnusedFolder = localTexUnusedFolder;
		}

		/// <summary>
		/// Register the Texture Handler instance for auditing via the API audit function.
		/// To be eligible for automatic auditing, the locally saved data must be in the form of an
		/// (int, string) Dictionary, where the key is the ID of the texture, and the string is its
		/// hash encoded in hex, which is also used in the local file's name. The saved data has to
		/// be serialised via MessagePackSerializer.
		/// </summary>
		/// <param name="name">Name of the plugin for display purposes</param>
		/// <param name="searchString">Key of the hash dictionary used when saving to PluginData, ASCII only</param>
		public void RegisterForAudit(string name, string searchString)
		{
			if (!auditPlugins.Contains(this))
			{
				auditPlugins.Add(this);
				auditPluginNames.Add(this, name);
				auditPluginSearchBytes.Add(this, Encoding.ASCII.GetBytes(searchString));
			}
		}

		internal static void AuditOptionDrawer(ConfigEntryBase configEntry)
		{
			if (!GUILayout.Button("Audit Local Files", (GUILayoutOption[])(object)new GUILayoutOption[1] { GUILayout.ExpandWidth(true) }))
			{
				return;
			}
			AuditLocalFiles();
			try
			{
				if (Chainloader.PluginInfos.TryGetValue("com.bepis.bepinex.configurationmanager", out var value) && value != null)
				{
					PropertyInfo property = ((object)value.Instance).GetType().GetProperty("DisplayingWindow", AccessTools.all);
					property.SetValue(value.Instance, false, null);
				}
			}
			catch (Exception ex)
			{
				KoikatuAPI.Logger.LogError((object)("Error closing ConfigurationManager window!\n" + ex.Message + "\n" + ex.StackTrace));
			}
		}

		private static void AuditLocalFiles()
		{
			//IL_01b7: Unknown result type (might be due to invalid IL or missing references)
			if (auditPlugins.Count == 0)
			{
				KoikatuAPI.Logger.LogMessage((object)"No plugins have registered for auditing!");
				return;
			}
			foreach (TextureSaveHandlerBase auditPlugin in auditPlugins)
			{
				auditUnusedTextures[auditPlugin] = new Dictionary<string, string>();
				auditMissingTextures[auditPlugin] = new Dictionary<string, List<string>>();
				auditFoundHashToFiles[auditPlugin] = new Dictionary<string, List<string>>();
				if (Directory.Exists(auditPlugin.LocalTexturePath))
				{
					string[] files = Directory.GetFiles(auditPlugin.LocalTexturePath, auditPlugin.LocalTexPrefix + "*", SearchOption.TopDirectoryOnly);
					string[] array = files;
					foreach (string text in array)
					{
						auditUnusedTextures[auditPlugin].Add(Regex.Match(text, "(?<=" + auditPlugin.LocalTexPrefix + ")[A-F0-9]+(?=\\.)").Value, text.Split(Path.DirectorySeparatorChar).Last());
					}
				}
				else
				{
					KoikatuAPI.Logger.LogMessage((object)("No local texture folder found for " + auditPluginNames[auditPlugin] + "!"));
				}
			}
			List<string> pngs = new List<string>();
			pngs.AddRange(Directory.GetFiles(Path.Combine(Paths.GameRootPath, "UserData\\chara"), "*.png", SearchOption.AllDirectories));
			pngs.AddRange(Directory.GetFiles(Path.Combine(Paths.GameRootPath, "UserData\\Studio\\scene"), "*.png", SearchOption.AllDirectories));
			auditAllFiles = pngs.Count;
			auditProcessedFiles = 0;
			auditNowPlugin = 0;
			auditRect = default(Rect);
			auditShow = true;
			int numThreads = Environment.ProcessorCount;
			auditRunningThread = numThreads;
			auditDoneCoroutine = ((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(AuditLocalFilesDone());
			for (int j = 0; j < numThreads; j++)
			{
				int nowOffset = j;
				ThreadingHelper.Instance.StartAsyncInvoke((Func<Action>)delegate
				{
					AuditLocalFilesProcessor(pngs, numThreads, nowOffset);
					auditRunningThread--;
					return (Action)null;
				});
			}
		}

		private static void AuditLocalFilesProcessor(List<string> pngs, int period, int offset)
		{
			lock (KoikatuAPI.Logger)
			{
				KoikatuAPI.Logger.LogDebug((object)$"Starting new local file processor with period {period} and offset {offset}!");
			}
			DateTime dateTime = new DateTime(2025, 10, 21);
			for (int i = offset; i < pngs.Count; i += period)
			{
				if (auditDoneCoroutine == null)
				{
					return;
				}
				string text = pngs[i];
				if (text != null && File.Exists(text) && File.GetLastWriteTime(text) > dateTime && new FileInfo(text).Length <= int.MaxValue)
				{
					byte[] fileData = File.ReadAllBytes(text);
					foreach (TextureSaveHandlerBase auditPlugin in auditPlugins)
					{
						ScourData(text, fileData, auditPlugin);
					}
				}
				lock (auditLock)
				{
					auditProcessedFiles++;
				}
			}
			lock (KoikatuAPI.Logger)
			{
				KoikatuAPI.Logger.LogDebug((object)$"Local file processor with offset {offset} done!");
			}
		}

		private static void ScourData(string file, byte[] fileData, TextureSaveHandlerBase plugin)
		{
			int startPos = 0;
			while (true)
			{
				int num = FindPosition(fileData, auditPluginSearchBytes[plugin], startPos);
				if (num < 0)
				{
					break;
				}
				int num2 = num + auditPluginSearchBytes[plugin].Length;
				int num3 = -1;
				int num4 = 0;
				switch (fileData[num2])
				{
				case 196:
					num3 = fileData[num2 + 1];
					num4 = 2;
					break;
				case 197:
					num3 = (fileData[num2 + 1] << 8) + fileData[num2 + 2];
					num4 = 3;
					break;
				case 198:
					num3 = (fileData[num2 + 1] << 16) + (fileData[num2 + 2] << 8) + fileData[num2 + 3];
					num4 = 4;
					break;
				}
				if (num3 == -1)
				{
					break;
				}
				try
				{
					byte[] array = fileData.Subset(num2 + num4, num3).ToArray();
					Dictionary<int, string> dictionary = MessagePackSerializer.Deserialize<Dictionary<int, string>>(array);
					if (dictionary != null && dictionary.Count > 0)
					{
						foreach (KeyValuePair<int, string> item in dictionary)
						{
							lock (auditFoundHashToFiles[plugin])
							{
								if (!auditFoundHashToFiles[plugin].TryGetValue(item.Value, out var value))
								{
									auditFoundHashToFiles[plugin].Add(item.Value, new List<string> { file });
								}
								else
								{
									lock (value)
									{
										value.Add(file);
									}
								}
							}
						}
					}
				}
				catch (Exception ex)
				{
					KoikatuAPI.Logger.LogError((object)("Error deserialising hash dictionary!\n" + ex.Message + "\n" + ex.StackTrace));
					break;
				}
				startPos = num2 + num3;
			}
		}

		private static int FindPosition(byte[] data, byte[] pattern, int startPos)
		{
			int num = startPos - 1;
			int result = -1;
			int num2 = 0;
			while (++num < data.Length)
			{
				if (data[num] == pattern[num2])
				{
					num2++;
					if (num2 == 1)
					{
						result = num;
					}
					if (num2 == pattern.Length)
					{
						return result;
					}
				}
				else
				{
					num2 = 0;
				}
			}
			return -1;
		}

		private static IEnumerator AuditLocalFilesDone()
		{
			while (auditRunningThread > 0)
			{
				yield return null;
			}
			foreach (TextureSaveHandlerBase auditPlugin in auditPlugins)
			{
				foreach (KeyValuePair<string, List<string>> item in auditFoundHashToFiles[auditPlugin])
				{
					if (!auditUnusedTextures[auditPlugin].Remove(item.Key))
					{
						auditMissingTextures[auditPlugin].Add(item.Key, item.Value);
					}
				}
			}
			auditDoneCoroutine = null;
		}

		private static void AuditWindowFunction(int windowID)
		{
			//IL_03df: Unknown result type (might be due to invalid IL or missing references)
			//IL_0413: Unknown result type (might be due to invalid IL or missing references)
			//IL_0418: Unknown result type (might be due to invalid IL or missing references)
			//IL_0564: Unknown result type (might be due to invalid IL or missing references)
			//IL_0598: Unknown result type (might be due to invalid IL or missing references)
			//IL_059d: Unknown result type (might be due to invalid IL or missing references)
			if (auditDoneCoroutine != null)
			{
				GUILayout.BeginVertical((GUILayoutOption[])(object)new GUILayoutOption[1] { GUILayout.ExpandWidth(true) });
				GUILayout.FlexibleSpace();
				GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.BeginVertical(GUI.skin.box, Array.Empty<GUILayoutOption>());
				GUILayout.Space(10f);
				GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.Label("Processing cards and scenes...", AuditBigText, Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.EndHorizontal();
				GUILayout.Space(10f);
				GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.Label($"{auditProcessedFiles} / {auditAllFiles}", AuditLabel, Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.EndHorizontal();
				GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.Label($"{Math.Round((double)auditProcessedFiles / (double)auditAllFiles, 3) * 100.0:0.0}%", AuditLabel, Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.EndHorizontal();
				GUILayout.Space(10f);
				GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				if (GUILayout.Button("Cancel", AuditButton, (GUILayoutOption[])(object)new GUILayoutOption[2]
				{
					GUILayout.Width(100f),
					GUILayout.Height(30f)
				}))
				{
					auditShow = false;
					((MonoBehaviour)KoikatuAPI.Instance).StopCoroutine(auditDoneCoroutine);
					auditDoneCoroutine = null;
				}
				GUILayout.FlexibleSpace();
				GUILayout.EndHorizontal();
				GUILayout.Space(10f);
				GUILayout.EndVertical();
				GUILayout.FlexibleSpace();
				GUILayout.EndHorizontal();
				GUILayout.FlexibleSpace();
				GUILayout.EndVertical();
				return;
			}
			GUILayout.BeginVertical(Array.Empty<GUILayoutOption>());
			GUILayout.Space(5f);
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.Space(5f);
			if (GUILayout.Button("<", AuditButton, (GUILayoutOption[])(object)new GUILayoutOption[2]
			{
				GUILayout.Width(30f),
				GUILayout.Height(30f)
			}))
			{
				auditNowPlugin--;
				if (auditNowPlugin < 0)
				{
					auditNowPlugin = auditPlugins.Count - 1;
				}
			}
			GUILayout.FlexibleSpace();
			GUILayout.Label($"({auditNowPlugin + 1}/{auditPlugins.Count}) {auditPluginNames[auditPlugins[auditNowPlugin]]} local file audit results", AuditBigText, Array.Empty<GUILayoutOption>());
			GUILayout.FlexibleSpace();
			if (GUILayout.Button(">", AuditButton, (GUILayoutOption[])(object)new GUILayoutOption[2]
			{
				GUILayout.Width(30f),
				GUILayout.Height(30f)
			}))
			{
				auditNowPlugin++;
				if (auditNowPlugin == auditPlugins.Count)
				{
					auditNowPlugin = 0;
				}
			}
			GUILayout.Space(5f);
			GUILayout.EndHorizontal();
			GUILayout.Space(10f);
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			GUILayout.BeginVertical(GUI.skin.box, (GUILayoutOption[])(object)new GUILayoutOption[1] { GUILayout.Width(300f) });
			if (auditUnusedTextures[auditPlugins[auditNowPlugin]] == null || auditUnusedTextures[auditPlugins[auditNowPlugin]].Count == 0)
			{
				GUILayout.BeginVertical(Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.Label("No unused textures found!", AuditLabel, Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.EndHorizontal();
				GUILayout.FlexibleSpace();
				GUILayout.EndVertical();
			}
			else
			{
				GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.Label("Unused textures", AuditLabel, Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.EndHorizontal();
				GUILayout.Space(5f);
				auditUnusedScroll = GUILayout.BeginScrollView(auditUnusedScroll, false, true, GUI.skin.label, GUI.skin.verticalScrollbar, GUI.skin.box, (GUILayoutOption[])(object)new GUILayoutOption[1] { GUILayout.ExpandHeight(true) });
				GUILayout.BeginVertical(Array.Empty<GUILayoutOption>());
				foreach (KeyValuePair<string, string> item in auditUnusedTextures[auditPlugins[auditNowPlugin]])
				{
					GUILayout.Label(item.Value, Array.Empty<GUILayoutOption>());
				}
				GUILayout.EndVertical();
				GUILayout.EndScrollView();
			}
			GUILayout.EndVertical();
			GUILayout.Space(10f);
			GUILayout.BeginVertical(GUI.skin.box, Array.Empty<GUILayoutOption>());
			if (auditMissingTextures[auditPlugins[auditNowPlugin]] == null || auditMissingTextures[auditPlugins[auditNowPlugin]].Count == 0)
			{
				GUILayout.BeginVertical(Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.Label("No missing textures found!", AuditLabel, Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.EndHorizontal();
				GUILayout.FlexibleSpace();
				GUILayout.EndVertical();
			}
			else
			{
				GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.Label("Missing textures", AuditLabel, Array.Empty<GUILayoutOption>());
				GUILayout.FlexibleSpace();
				GUILayout.EndHorizontal();
				GUILayout.Space(5f);
				auditMissingScroll = GUILayout.BeginScrollView(auditMissingScroll, false, true, GUI.skin.label, GUI.skin.verticalScrollbar, GUI.skin.box, (GUILayoutOption[])(object)new GUILayoutOption[1] { GUILayout.ExpandHeight(true) });
				GUILayout.BeginVertical(Array.Empty<GUILayoutOption>());
				foreach (KeyValuePair<string, List<string>> item2 in auditMissingTextures[auditPlugins[auditNowPlugin]])
				{
					GUILayout.BeginVertical(GUI.skin.box, (GUILayoutOption[])(object)new GUILayoutOption[1] { GUILayout.ExpandWidth(true) });
					GUILayout.Label("Missing texture hash: " + item2.Key, AuditLabel, Array.Empty<GUILayoutOption>());
					GUILayout.Label("Used by:\n" + string.Join(",\n", item2.Value.ToArray()), AuditLabel, Array.Empty<GUILayoutOption>());
					GUILayout.EndVertical();
					GUILayout.Space(3f);
				}
				GUILayout.EndVertical();
				GUILayout.EndScrollView();
			}
			GUILayout.EndVertical();
			GUILayout.Space(4f);
			GUILayout.EndHorizontal();
			GUILayout.Space(10f);
			GUILayout.BeginHorizontal(Array.Empty<GUILayoutOption>());
			if (GUILayout.Button("Delete unused files", AuditWarnButton, (GUILayoutOption[])(object)new GUILayoutOption[1] { GUILayout.Height(30f) }))
			{
				foreach (KeyValuePair<string, string> item3 in auditUnusedTextures[auditPlugins[auditNowPlugin]])
				{
					File.Delete(Path.Combine(auditPlugins[auditNowPlugin].LocalTexturePath, item3.Value));
				}
				auditUnusedTextures[auditPlugins[auditNowPlugin]].Clear();
			}
			GUILayout.Space(5f);
			if (GUILayout.Button("Move unused files to '" + auditPlugins[auditNowPlugin].LocalTexUnusedFolder + "' folder", AuditButton, (GUILayoutOption[])(object)new GUILayoutOption[1] { GUILayout.Height(30f) }))
			{
				string text = Path.Combine(auditPlugins[auditNowPlugin].LocalTexturePath, auditPlugins[auditNowPlugin].LocalTexUnusedFolder);
				if (!Directory.Exists(text))
				{
					Directory.CreateDirectory(text);
				}
				foreach (KeyValuePair<string, string> item4 in auditUnusedTextures[auditPlugins[auditNowPlugin]])
				{
					File.Move(Path.Combine(auditPlugins[auditNowPlugin].LocalTexturePath, item4.Value), Path.Combine(text, item4.Value));
				}
				auditUnusedTextures[auditPlugins[auditNowPlugin]].Clear();
			}
			GUILayout.Space(5f);
			if (GUILayout.Button("Close", AuditButton, (GUILayoutOption[])(object)new GUILayoutOption[1] { GUILayout.Height(30f) }))
			{
				auditUnusedTextures.Clear();
				auditMissingTextures.Clear();
				auditFoundHashToFiles.Clear();
				auditShow = false;
			}
			GUILayout.Space(4f);
			GUILayout.EndHorizontal();
			GUILayout.Space(4f);
			GUILayout.EndVertical();
		}

		internal static void DoOnGUI()
		{
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			//IL_004e: Unknown result type (might be due to invalid IL or missing references)
			//IL_006a: Unknown result type (might be due to invalid IL or missing references)
			//IL_007b: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e3: Expected O, but got Unknown
			//IL_00de: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
			if (auditShow)
			{
				Rect val = default(Rect);
				((Rect)(ref val))..ctor(0f, 0f, (float)Screen.width, (float)Screen.height);
				for (int i = 0; i < 4; i++)
				{
					GUI.Box(val, "");
				}
				((Rect)(ref auditRect)).position = new Vector2(((float)Screen.width - ((Rect)(ref auditRect)).size.x) / 2f, ((float)Screen.height - ((Rect)(ref auditRect)).size.y) / 2f);
				float num = Mathf.Clamp(Screen.width / 2, 960, 1280);
				auditRect = GUILayout.Window(42069, auditRect, new WindowFunction(AuditWindowFunction), "", AuditWindow, (GUILayoutOption[])(object)new GUILayoutOption[2]
				{
					GUILayout.MinWidth(num),
					GUILayout.MinHeight((float)(Screen.height * 4 / 5))
				});
				IMGUIUtils.EatInputInRect(val);
			}
		}

		/// <summary>
		/// Save the provided data with the current settings
		/// </summary>
		/// <param name="pluginData">PluginData being populated in the save process</param>
		/// <param name="key">Key to use to save textures</param>
		/// <param name="data">Texture data to be saved</param>
		/// <param name="isCharaController">Whether a CharaCustomFunctionController (true), or a SceneCustomFunctionController (false) is calling the save method</param>
		public virtual void Save(PluginData pluginData, string key, object data, bool isCharaController)
		{
			switch (DetermineSaveType())
			{
			case 2:
				SaveLocal(pluginData, key, data, isCharaController);
				break;
			case 1:
				SaveDeduped(pluginData, key, data, isCharaController);
				break;
			default:
				SaveBundled(pluginData, key, data, isCharaController);
				break;
			}
		}

		/// <summary>
		/// Determine save type and then load data from the provided PluginData
		/// </summary>
		/// <param name="pluginData">PluginData being loaded</param>
		/// <param name="key">Key to use to acquire data from PluginData</param>
		/// <param name="isCharaController">Whether a CharaCustomFunctionController (true), or a SceneCustomFunctionController (false) is calling the save method</param>
		public virtual T Load<T>(PluginData pluginData, string key, bool isCharaController)
		{
			if (IsBundled(pluginData, key, out var data))
			{
				return (T)LoadBundled(pluginData, key, data, isCharaController);
			}
			if (IsDeduped(pluginData, key, out var data2))
			{
				return (T)LoadDeduped(pluginData, key, data2, isCharaController);
			}
			if (IsLocal(pluginData, key, out var data3))
			{
				return (T)LoadLocal(pluginData, key, data3, isCharaController);
			}
			return (T)DefaultData();
		}

		/// <summary>
		/// What to return when no data is able to be loaded.
		/// </summary>
		protected abstract object DefaultData();

		/// <summary>
		/// Determines whether the provided data was saved as bundled
		/// </summary>
		/// <param name="pluginData">ExtSave data being loaded</param>
		/// <param name="key">Texture data identifier</param>
		/// <param name="data">Bundled data extracted from pluginData</param>
		protected abstract bool IsBundled(PluginData pluginData, string key, out object data);

		/// <summary>
		/// Save the provided data with the provided key as bundled
		/// </summary>
		/// <param name="pluginData">PluginData being populated in the save process</param>
		/// <param name="key">Key to use to save textures</param>
		/// <param name="data">Texture data to be saved</param>
		/// <param name="isCharaController">Whether a CharaCustomFunctionController (true), or a SceneCustomFunctionController (false) is calling the save method</param>
		protected abstract void SaveBundled(PluginData pluginData, string key, object data, bool isCharaController = false);

		/// <summary>
		/// Load bundled data from the provided PluginData
		/// </summary>
		/// <param name="pluginData">PluginData being loaded</param>
		/// <param name="key">Key to use to acquire data from PluginData</param>
		/// <param name="data">Data acquired from IsLocal immediately before this function</param>
		/// <param name="isCharaController">Whether a CharaCustomFunctionController (true), or a SceneCustomFunctionController (false) is calling the save method</param>
		protected abstract object LoadBundled(PluginData pluginData, string key, object data, bool isCharaController = false);

		/// <summary>
		/// Determines whether the provided data was saved as deduped
		/// </summary>
		/// <param name="pluginData">ExtSave data being loaded</param>
		/// <param name="key">Texture data identifier</param>
		/// <param name="data">Deduped data extracted from pluginData</param>
		protected abstract bool IsDeduped(PluginData pluginData, string key, out object data);

		/// <summary>
		/// Save the provided data with the provided key as deduped
		/// </summary>
		/// <param name="pluginData">PluginData being populated in the save process</param>
		/// <param name="key">Key to use to save textures</param>
		/// <param name="data">Texture data to be saved</param>
		/// <param name="isCharaController">Whether a CharaCustomFunctionController (true), or a SceneCustomFunctionController (false) is calling the save method</param>
		protected abstract void SaveDeduped(PluginData pluginData, string key, object data, bool isCharaController = false);

		/// <summary>
		/// Load deduped data from the provided PluginData
		/// </summary>
		/// <param name="pluginData">PluginData being loaded</param>
		/// <param name="key">Key to use to acquire data from PluginData</param>
		/// <param name="data">Data acquired from IsLocal immediately before this function</param>
		/// <param name="isCharaController">Whether a CharaCustomFunctionController (true), or a SceneCustomFunctionController (false) is calling the save method</param>
		protected abstract object LoadDeduped(PluginData pluginData, string key, object data, bool isCharaController = false);

		/// <summary>
		/// Determines whether the provided data was saved as local
		/// </summary>
		/// <param name="pluginData">ExtSave data being loaded</param>
		/// <param name="key">Texture data identifier</param>
		/// <param name="data">Local data extracted from pluginData</param>
		protected abstract bool IsLocal(PluginData pluginData, string key, out object data);

		/// <summary>
		/// Save the provided data with the provided key as local
		/// </summary>
		/// <param name="pluginData">PluginData being populated in the save process</param>
		/// <param name="key">Key to use to save textures</param>
		/// <param name="data">Texture data to be saved</param>
		/// <param name="isCharaController">Whether a CharaCustomFunctionController (true), or a SceneCustomFunctionController (false) is calling the save method</param>
		protected abstract void SaveLocal(PluginData pluginData, string key, object data, bool isCharaController = false);

		/// <summary>
		/// Load local data from the provided PluginData
		/// </summary>
		/// <param name="pluginData">PluginData being loaded</param>
		/// <param name="key">Key to use to acquire data from PluginData</param>
		/// <param name="data">Data acquired from IsLocal immediately before this function</param>
		/// <param name="isCharaController">Whether a CharaCustomFunctionController (true), or a SceneCustomFunctionController (false) is calling the save method</param>
		protected abstract object LoadLocal(PluginData pluginData, string key, object data, bool isCharaController = false);

		internal static string AddLocalPrefixToCard(string current)
		{
			if (!IsAutoSave() && CharaLocalTextures.SaveType == CharaTextureSaveType.Local)
			{
				return "LOCAL_" + current;
			}
			return current;
		}

		private static bool IsAutoSave()
		{
			if (Chainloader.PluginInfos.TryGetValue("com.deathweasel.bepinex.autosave", out var value) && (Object)(object)((value != null) ? value.Instance : null) != (Object)null)
			{
				return (bool)(((object)value.Instance).GetType().GetField("Autosaving")?.GetValue(null) ?? ((object)false));
			}
			return false;
		}

		private static int DetermineSaveType()
		{
			if (StudioAPI.InsideStudio)
			{
				return (int)SceneLocalTextures.SaveType;
			}
			if (MakerAPI.InsideMaker)
			{
				return (int)CharaLocalTextures.SaveType;
			}
			return 0;
		}
	}
	/// <summary>
	/// API for easily displaying tooltips in game and studio.
	/// </summary>
	public static class GlobalTooltips
	{
		/// <summary>
		/// Information required to show a tooltip. Can be destroyed to unregister it.
		/// </summary>
		public sealed class Tooltip : IDisposable
		{
			private string _text;

			/// <summary>
			/// Whether this tooltip has been destroyed.
			/// </summary>
			public bool IsDestroyed { get; private set; }

			/// <summary>
			/// The text displayed in the tooltip.
			/// </summary>
			public string Text
			{
				get
				{
					return _text;
				}
				set
				{
					_text = value ?? "";
				}
			}

			/// <summary>
			/// Maximum width of the tooltip in pixels. Default is uncapped.
			/// </summary>
			public int MaxWidth { get; set; } = int.MaxValue;

			/// <summary>
			/// Minimum width of the tooltip in pixels. Default is uncapped.
			/// </summary>
			public int MinWidth { get; set; }

			/// <summary>
			/// Creates a new Tooltip instance.
			/// </summary>
			/// <param name="text">The tooltip text.</param>
			public Tooltip(string text)
			{
				Text = text ?? throw new ArgumentNullException("text");
			}

			/// <inheritdoc />
			void IDisposable.Dispose()
			{
				Unregister();
			}

			/// <summary>
			/// Remove the tooltip from existence. The tooltip cannot be used after this and has to be recreated.
			/// </summary>
			public void Unregister()
			{
				IsDestroyed = true;
			}
		}

		private const float TooltipDelay = 0.5f;

		private static readonly Dictionary<GameObject, Tooltip> _tooltips = new Dictionary<GameObject, Tooltip>();

		private static GUIStyle _tooltipStyle;

		private static GUIContent _tooltipContent;

		private static Texture2D _tooltipBackground;

		private static Tooltip _previouslyHovered;

		private static Tooltip _currentlyDisplayed;

		private static float _hoverStartTime;

		private static Vector2 _mousePosition;

		/// <inheritdoc cref="M:KKAPI.Utilities.GlobalTooltips.RegisterTooltip(UnityEngine.GameObject,KKAPI.Utilities.GlobalTooltips.Tooltip)" />
		/// <param name="target">GameObject to attach the tooltip to.</param>
		/// <param name="text">The text to display in the tooltip.</param>
		/// <returns>A Tooltip object that can be used to update or remove the tooltip.</returns>
		public static Tooltip RegisterTooltip(GameObject target, string text)
		{
			Tooltip tooltip = new Tooltip(text);
			RegisterTooltip(target, tooltip);
			return tooltip;
		}

		/// <summary>
		/// Show a tooltip when user hovers over the target.
		/// Only works for objects that block mouse raycasts (e.g. UI elements, move gizmos).
		/// Tooltip does not show if the object is obstructed by another blocking object or by an IMGUI window.
		/// </summary>
		/// <param name="target">GameObject to attach the tooltip to.</param>
		/// <param name="tooltip">The tooltip to attach.</param>
		public static void RegisterTooltip(GameObject target, Tooltip tooltip)
		{
			if ((Object)(object)target == (Object)null)
			{
				throw new ArgumentNullException("target");
			}
			if (tooltip == null)
			{
				throw new ArgumentNullException("tooltip");
			}
			if (_tooltips.ContainsKey(target))
			{
				KoikatuAPI.Logger.LogWarning((object)("A tooltip is already registered for " + ((Object)target).name + " - it will be replaced!" + (KoikatuAPI.EnableDebugLogging ? ("\n" + new StackTrace()) : null)));
			}
			_tooltips[target] = tooltip;
		}

		internal static void Update()
		{
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_001e: Expected O, but got Unknown
			//IL_0039: Unknown result type (might be due to invalid IL or missing references)
			//IL_004d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0052: Unknown result type (might be due to invalid IL or missing references)
			//IL_0053: Unknown result type (might be due to invalid IL or missing references)
			//IL_0058: Unknown result type (might be due to invalid IL or missing references)
			//IL_0059: Unknown result type (might be due to invalid IL or missing references)
			//IL_0063: Unknown result type (might be due to invalid IL or missing references)
			//IL_0073: Expected O, but got Unknown
			//IL_0073: Unknown result type (might be due to invalid IL or missing references)
			//IL_007a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0086: Expected O, but got Unknown
			//IL_0086: Unknown result type (might be due to invalid IL or missing references)
			//IL_0090: Expected O, but got Unknown
			if ((Object)(object)_tooltipBackground == (Object)null)
			{
				_tooltipBackground = new Texture2D(1, 1, (TextureFormat)5, false);
				_tooltipBackground.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.65f));
				_tooltipBackground.Apply();
				_tooltipStyle = new GUIStyle
				{
					normal = new GUIStyleState
					{
						textColor = Color.white,
						background = _tooltipBackground
					},
					wordWrap = true,
					alignment = (TextAnchor)4
				};
				_tooltipContent = new GUIContent();
			}
			UpdateTooltipSelection();
		}

		internal static void OnGUI()
		{
			DrawTooltip();
		}

		private static void UpdateTooltipSelection()
		{
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Expected O, but got Unknown
			//IL_003f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			EventSystem current = EventSystem.current;
			if ((Object)(object)current == (Object)null)
			{
				return;
			}
			Tooltip value = null;
			if (!GUIUtility.mouseUsed)
			{
				PointerInputModule val = (PointerInputModule)current.currentInputModule;
				PointerEventData val2 = default(PointerEventData);
				val.GetPointerData(-1, ref val2, false);
				if (((val2 != null) ? val2.pointerEnter : null) != null)
				{
					_mousePosition = val2.position;
					if (_tooltips.TryGetValue(val2.pointerEnter, out value) && value.IsDestroyed)
					{
						_tooltips.Remove(val2.pointerEnter);
						value = null;
					}
				}
			}
			if (value != _previouslyHovered)
			{
				_previouslyHovered = value;
				_hoverStartTime = Time.realtimeSinceStartup;
			}
			if (_previouslyHovered != null && Time.realtimeSinceStartup - _hoverStartTime >= 0.5f)
			{
				_currentlyDisplayed = _previouslyHovered;
			}
			else
			{
				_currentlyDisplayed = null;
			}
		}

		private static void DrawTooltip()
		{
			//IL_0079: Unknown result type (might be due to invalid IL or missing references)
			//IL_007e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0088: Unknown result type (might be due to invalid IL or missing references)
			//IL_0095: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
			if (_currentlyDisplayed != null)
			{
				_tooltipContent.text = _currentlyDisplayed.Text;
				float num = default(float);
				float num2 = default(float);
				_tooltipStyle.CalcMinMaxWidth(_tooltipContent, ref num, ref num2);
				int num3 = Mathf.Clamp((int)num2 + 10, Mathf.Max(_currentlyDisplayed.MinWidth, (int)num), Mathf.Min(_currentlyDisplayed.MaxWidth, Screen.width / 3));
				float num4 = _tooltipStyle.CalcHeight(_tooltipContent, (float)num3) + 10f;
				Vector2 mousePosition = _mousePosition;
				mousePosition.y = (float)Screen.height - mousePosition.y;
				float num5 = ((mousePosition.x + (float)num3 > (float)Screen.width) ? ((float)(Screen.width - num3)) : mousePosition.x);
				float num6 = ((mousePosition.y + 25f + num4 > (float)Screen.height) ? (mousePosition.y - 2f - num4) : (mousePosition.y + 25f));
				GUI.Box(new Rect(num5, num6, (float)num3, num4), _tooltipContent, _tooltipStyle);
			}
		}
	}
	internal class ApiEventExecutionLogger
	{
		[ThreadStatic]
		private static ApiEventExecutionLogger _eventLogger;

		private StringBuilder _sb;

		private Stopwatch _swPlug;

		private Stopwatch _swTotal;

		private int _pluginCounter;

		private int _handlerCounter;

		private bool _running;

		private bool _addedPluginHeader;

		public static ApiEventExecutionLogger GetEventLogger()
		{
			if (_eventLogger == null || _eventLogger._running)
			{
				return _eventLogger = new ApiEventExecutionLogger();
			}
			return _eventLogger;
		}

		private ApiEventExecutionLogger()
		{
		}

		public void Begin(string eventName, string targetName)
		{
			if (!KoikatuAPI.EnableDebugLogging)
			{
				_running = false;
				return;
			}
			if (_sb == null)
			{
				_swPlug = new Stopwatch();
				_swTotal = new Stopwatch();
				_sb = new StringBuilder();
			}
			else
			{
				_sb.Length = 0;
			}
			_running = true;
			_addedPluginHeader = false;
			_sb.Append("Finished raising event: ").Append(eventName);
			if (targetName != null)
			{
				_sb.Append(" | Target: ").Append(targetName);
			}
			_pluginCounter = 0;
			_handlerCounter = 0;
			_swTotal.Reset();
			_swTotal.Start();
		}

		public void PluginStart()
		{
			if (_running)
			{
				if (!_addedPluginHeader)
				{
					_sb.AppendLine().Append("___/ ").Append("Controllers:");
					_addedPluginHeader = true;
				}
				_swPlug.Start();
			}
		}

		public void PluginEnd(MonoBehaviour pluginBehaviour)
		{
			if (_running)
			{
				PluginEnd(((object)pluginBehaviour).GetType().FullName);
			}
		}

		public void PluginEnd(string pluginName)
		{
			if (_running)
			{
				_swPlug.Stop();
				LogEnd(++_pluginCounter, pluginName ?? "NULL", _swPlug.ElapsedMilliseconds);
				_swPlug.Reset();
			}
		}

		public void EventHandlerBegin(string eventName)
		{
			if (_running)
			{
				_sb.AppendLine().Append("___/ ").Append(eventName)
					.Append(" event handlers:");
				_handlerCounter = 0;
			}
		}

		public void EventHandlerStart()
		{
			if (_running)
			{
				_swPlug.Start();
			}
		}

		public void EventHandlerEnd(MethodInfo handler)
		{
			if (_running)
			{
				_swPlug.Stop();
				string text = handler.DeclaringType?.FullName;
				if (text != null && text.StartsWith("KKAPI.Chara.CharacterExtensions+<>c__DisplayClass4_0`2[["))
				{
					text = text.Substring("KKAPI.Chara.CharacterExtensions+<>c__DisplayClass4_0`2[[".Length, text.IndexOfAny(new char[2] { ',', ']' }, "KKAPI.Chara.CharacterExtensions+<>c__DisplayClass4_0`2[[".Length) - "KKAPI.Chara.CharacterExtensions+<>c__DisplayClass4_0`2[[".Length);
				}
				LogEnd(++_handlerCounter, (text ?? "NULL") + "::" + handler.Name, _swPlug.ElapsedMilliseconds);
				_swPlug.Reset();
			}
		}

		private void LogEnd(int count, string fullName, long milliseconds)
		{
			_sb.AppendLine().Append("#").Append(count.ToString("D2"))
				.Append(" ")
				.Append(fullName.PadRight(62))
				.Append("\t - ")
				.Append(milliseconds)
				.Append("ms ")
				.Append(new string('<', (int)(milliseconds / 20)));
		}

		public void End()
		{
			_running = false;
			if (_sb != null)
			{
				_sb.AppendLine().Append("____ ").Append("Total: ")
					.Append(_swTotal.ElapsedMilliseconds)
					.Append("ms");
				KoikatuAPI.Logger.LogDebug((object)_sb.ToString());
			}
		}
	}
	/// <summary>
	/// Provides a comprehensive set of utilities for performing operations on curves, including interpolation via Catmull-Rom splines and Bezier curves.
	/// </summary>
	public class Curve
	{
		/// <summary>
		/// A collection of predefined interpolation templates used for calculating positions along curves with various behaviors.
		/// </summary>
		/// <remarks>
		/// This struct includes methods for linear interpolation, easing (in, out, and in-out), smooth stepping, and step functions.
		/// </remarks>
		[StructLayout(LayoutKind.Sequential, Size = 1)]
		public struct Templates
		{
			/// <summary>
			/// Performs linear interpolation between two points to calculate a position at a specific interpolation value.
			/// </summary>
			/// <param name="t">The interpolation factor, ranging from 0 (start) to 1 (end), that determines the position along the linear curve.</param>
			/// <returns>A <see cref="T:UnityEngine.Vector2" /> representing the interpolated position along the linear curve.</returns>
			public static Vector2 Linear(float t)
			{
				//IL_0002: Unknown result type (might be due to invalid IL or missing references)
				return new Vector2(t, t);
			}

			/// <summary>
			/// Performs easing interpolation between two points to calculate a position at a specific interpolation value, using a predefined ease-in-out curve.
			/// </summary>
			/// <param name="t">The interpolation factor, ranging from 0 (start) to 1 (end), that determines the position along the easing curve.</param>
			/// <returns>A <see cref="T:UnityEngine.Vector2" /> representing the interpolated position along the easing curve.</returns>
			public static Vector2 Ease(float t)
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				//IL_000f: Unknown result type (might be due to invalid IL or missing references)
				//IL_001e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0023: Unknown result type (might be due to invalid IL or missing references)
				//IL_0029: Unknown result type (might be due to invalid IL or missing references)
				return Bezier(Vector2.zero, new Vector2(0.25f, 0.1f), new Vector2(0.25f, 1f), Vector2.one, t);
			}

			/// <summary>
			/// Performs an ease-in interpolation between two points to calculate a position at a specific interpolation value, resulting in a slower start and faster end.
			/// </summary>
			/// <param name="t">The interpolation factor, ranging from 0 (start) to 1 (end), that determines the position along the ease-in curve.</param>
			/// <returns>A <see cref="T:UnityEngine.Vector2" /> representing the interpolated position along the ease-in curve.</returns>
			public static Vector2 EaseIn(float t)
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				//IL_000f: Unknown result type (might be due to invalid IL or missing references)
				//IL_0014: Unknown result type (might be due to invalid IL or missing references)
				//IL_0019: Unknown result type (might be due to invalid IL or missing references)
				//IL_001f: Unknown result type (might be due to invalid IL or missing references)
				return Bezier(Vector2.zero, new Vector2(0.42f, 0f), Vector2.one, Vector2.one, t);
			}

			/// <summary>
			/// Calculates a position on an ease-out curved trajectory for a given interpolation value.
			/// </summary>
			/// <param name="t">The interpolation factor, ranging from 0 (start) to 1 (end), that determines the position along the ease-out curve.</param>
			/// <returns>A <see cref="T:UnityEngine.Vector2" /> representing the interpolated position along the ease-out curve.</returns>
			public static Vector2 EaseOut(float t)
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				//IL_0005: Unknown result type (might be due to invalid IL or missing references)
				//IL_0014: Unknown result type (might be due to invalid IL or missing references)
				//IL_0019: Unknown result type (might be due to invalid IL or missing references)
				//IL_001f: Unknown result type (might be due to invalid IL or missing references)
				return Bezier(Vector2.zero, Vector2.zero, new Vector2(0.58f, 1f), Vector2.one, t);
			}

			/// <summary>
			/// Calculates a position along an ease-in-out interpolation curve at a specific interpolation value.
			/// </summary>
			/// <param name="t">The interpolation factor, ranging from 0 (start) to 1 (end), that determines the position along the ease-in-out curve.</param>
			/// <returns>A <see cref="T:UnityEngine.Vector2" /> representing the interpolated position along the ease-in-out curve.</returns>
			public static Vector2 EaseInOut(float t)
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				//IL_000f: Unknown result type (might be due to invalid IL or missing references)
				//IL_001e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0023: Unknown result type (might be due to invalid IL or missing references)
				//IL_0029: Unknown result type (might be due to invalid IL or missing references)
				return Bezier(Vector2.zero, new Vector2(0.42f, 0f), new Vector2(0.58f, 1f), Vector2.one, t);
			}

			/// <summary>
			/// Computes a smooth step interpolation between two points to calculate a position at a specific interpolation value.
			/// </summary>
			/// <param name="t">The interpolation factor, ranging from 0 (start) to 1 (end), that determines the position along the smooth curve.</param>
			/// <returns>A <see cref="T:UnityEngine.Vector2" /> representing the interpolated position along the smooth step curve.</returns>
			public static Vector2 SmoothStep(float t)
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				//IL_0005: Unknown result type (might be due to invalid IL or missing references)
				//IL_0014: Unknown result type (might be due to invalid IL or missing references)
				//IL_0023: Unknown result type (might be due to invalid IL or missing references)
				//IL_0029: Unknown result type (might be due to invalid IL or missing references)
				return Bezier(Vector2.zero, Vector2.one, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), t);
			}

			/// <summary>
			/// Evaluates a step function to return a discrete position based on the input value.
			/// </summary>
			/// <param name="t">The input value to evaluate, typically ranging from 0 to 1. Values less than 0.5 will return <see cref="P:UnityEngine.Vector2.zero" />, and values greater or equal to 0.5 will return <see cref="P:UnityEngine.Vector2.one" />.</param>
			/// <returns>A <see cref="T:UnityEngine.Vector2" /> that represents the output of the step function.</returns>
			public static Vector2 Step(float t)
			{
				//IL_000e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0008: Unknown result type (might be due to invalid IL or missing references)
				if (!(t < 0.5f))
				{
					return Vector2.one;
				}
				return Vector2.zero;
			}

			/// <summary>
			/// Computes a step interpolation between two values, returning either the starting or ending point based on the comparison with a threshold.
			/// </summary>
			/// <param name="t">A value in the range [0, 1] which is compared against the threshold to determine the return value.</param>
			/// <param name="mid">The threshold value, defaulting to 0.5, which determines the transition point between the two outputs.</param>
			/// <returns>A <see cref="T:UnityEngine.Vector2" /> representing either the starting point (Vector2.zero) if below the threshold or the ending point (Vector2.one) if above the threshold.</returns>
			public static Vector2 Step(float t, float mid = 0.5f)
			{
				//IL_000a: Unknown result type (might be due to invalid IL or missing references)
				//IL_0004: Unknown result type (might be due to invalid IL or missing references)
				if (!(t < mid))
				{
					return Vector2.one;
				}
				return Vector2.zero;
			}

			/// <summary>
			/// Evaluates a step function to determine a position based on a threshold at the start of the interpolation range.
			/// </summary>
			/// <param name="t">The input value for the step function, ranging from 0 to 1. Values less than 0.01 return zero; otherwise, one.</param>
			/// <returns>A <see cref="T:UnityEngine.Vector2" /> that is either zero or one based on the evaluation of the input value.</returns>
			public static Vector2 StepStart(float t)
			{
				//IL_000e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0008: Unknown result type (might be due to invalid IL or missing references)
				if (!(t < 0.01f))
				{
					return Vector2.one;
				}
				return Vector2.zero;
			}

			/// <summary>
			/// Determines whether the input interpolation factor is near the end of the range, returning either zero or one.
			/// </summary>
			/// <param name="t">The interpolation factor, generally ranging from 0 to 1, used to determine the step output.</param>
			/// <returns>A <see cref="T:UnityEngine.Vector2" /> that returns zero if the input is less than 0.99, and one otherwise.</returns>
			public static Vector2 StepEnd(float t)
			{
				//IL_000e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0008: Unknown result type (might be due to invalid IL or missing references)
				if (!(t < 0.99f))
				{
					return Vector2.one;
				}
				return Vector2.zero;
			}
		}

		/// <summary>
		/// Performs Catmull-Rom spline interpolation between four points to calculate a position at a specific interpolation value.
		/// </summary>
		/// <param name="p0">The control point preceding the starting point of the interpolation segment.</param>
		/// <param name="p1">The starting point of the interpolation segment.</param>
		/// <param name="p2">The ending point of the interpolation segment.</param>
		/// <param name="p3">The control point following the ending point of the interpolation segment.</param>
		/// <param name="t">The interpolation factor, ranging from 0 (start) to 1 (end), that determines the position along the segment.</param>
		/// <returns>A <see cref="T:UnityEngine.Vector4" /> representing the interpolated position along the Catmull-Rom spline.</returns>
		public static Vector4 CatmullRom(Vector4 p0, Vector4 p1, Vector4 p2, Vector4 p3, float t)
		{
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Unknown result type (might be due to invalid IL or missing references)
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			//IL_0029: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Unknown result type (might be due to invalid IL or missing references)
			//IL_0039: Unknown result type (might be due to invalid IL or missing references)
			//IL_0043: Unknown result type (might be due to invalid IL or missing references)
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_0049: Unknown result type (might be due to invalid IL or missing references)
			//IL_0053: Unknown result type (might be due to invalid IL or missing references)
			//IL_0054: Unknown result type (might be due to invalid IL or missing references)
			//IL_0059: Unknown result type (might be due to invalid IL or missing references)
			//IL_005e: Unknown result type (might be due to invalid IL or missing references)
			//IL_005f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0065: Unknown result type (might be due to invalid IL or missing references)
			//IL_006a: Unknown result type (might be due to invalid IL or missing references)
			//IL_006f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0070: Unknown result type (might be due to invalid IL or missing references)
			//IL_007a: Unknown result type (might be due to invalid IL or missing references)
			//IL_007b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0080: Unknown result type (might be due to invalid IL or missing references)
			//IL_008a: Unknown result type (might be due to invalid IL or missing references)
			//IL_008b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0090: Unknown result type (might be due to invalid IL or missing references)
			//IL_0095: Unknown result type (might be due to invalid IL or missing references)
			//IL_0096: Unknown result type (might be due to invalid IL or missing references)
			//IL_009c: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
			float num = t * t;
			float num2 = num * t;
			return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * num + (-p0 + 3f * p1 - 3f * p2 + p3) * num2);
		}

		/// <summary>
		/// Performs Catmull-Rom spline interpolation between four points to calculate a position at a specific interpolation value.
		/// </summary>
		/// <param name="p0">The control point preceding the starting point of the interpolation segment.</param>
		/// <param name="p1">The starting point of the interpolation segment.</param>
		/// <param name="p2">The ending point of the interpolation segment.</param>
		/// <param name="p3">The control point following the ending point of the interpolation segment.</param>
		/// <param name="t">The interpolation factor, ranging from 0 (start) to 1 (end), that determines the position along the segment.</param>
		/// <returns>A <see cref="T:UnityEngine.Vector3" /> representing the interpolated position along the Catmull-Rom spline.</returns>
		public static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
		{
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Unknown result type (might be due to invalid IL or missing references)
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			//IL_0029: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Unknown result type (might be due to invalid IL or missing references)
			//IL_0039: Unknown result type (might be due to invalid IL or missing references)
			//IL_0043: Unknown result type (might be due to invalid IL or missing references)
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_0049: Unknown result type (might be due to invalid IL or missing references)
			//IL_0053: Unknown result type (might be due to invalid IL or missing references)
			//IL_0054: Unknown result type (might be due to invalid IL or missing references)
			//IL_0059: Unknown result type (might be due to invalid IL or missing references)
			//IL_005e: Unknown result type (might be due to invalid IL or missing references)
			//IL_005f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0065: Unknown result type (might be due to invalid IL or missing references)
			//IL_006a: Unknown result type (might be due to invalid IL or missing references)
			//IL_006f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0070: Unknown result type (might be due to invalid IL or missing references)
			//IL_007a: Unknown result type (might be due to invalid IL or missing references)
			//IL_007b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0080: Unknown result type (might be due to invalid IL or missing references)
			//IL_008a: Unknown result type (might be due to invalid IL or missing references)
			//IL_008b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0090: Unknown result type (might be due to invalid IL or missing references)
			//IL_0095: Unknown result type (might be due to invalid IL or missing references)
			//IL_0096: Unknown result type (might be due to invalid IL or missing references)
			//IL_009c: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
			float num = t * t;
			float num2 = num * t;
			return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * num + (-p0 + 3f * p1 - 3f * p2 + p3) * num2);
		}

		/// <summary>
		/// Performs Catmull-Rom spline interpolation between four points to calculate a position at a specific interpolation value.
		/// </summary>
		/// <param name="p0">The control point preceding the starting point of the interpolation segment.</param>
		/// <param name="p1">The starting point of the interpolation segment.</param>
		/// <param name="p2">The ending point of the interpolation segment.</param>
		/// <param name="p3">The control point following the ending point of the interpolation segment.</param>
		/// <param name="t">The interpolation factor, ranging from 0 (start) to 1 (end), that determines the position along the segment.</param>
		/// <returns>A <see cref="T:UnityEngine.Vector2" /> representing the interpolated position along the Catmull-Rom spline.</returns>
		public static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
		{
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Unknown result type (might be due to invalid IL or missing references)
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			//IL_0029: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Unknown result type (might be due to invalid IL or missing references)
			//IL_0039: Unknown result type (might be due to invalid IL or missing references)
			//IL_0043: Unknown result type (might be due to invalid IL or missing references)
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_0049: Unknown result type (might be due to invalid IL or missing references)
			//IL_0053: Unknown result type (might be due to invalid IL or missing references)
			//IL_0054: Unknown result type (might be due to invalid IL or missing references)
			//IL_0059: Unknown result type (might be due to invalid IL or missing references)
			//IL_005e: Unknown result type (might be due to invalid IL or missing references)
			//IL_005f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0065: Unknown result type (might be due to invalid IL or missing references)
			//IL_006a: Unknown result type (might be due to invalid IL or missing references)
			//IL_006f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0070: Unknown result type (might be due to invalid IL or missing references)
			//IL_007a: Unknown result type (might be due to invalid IL or missing references)
			//IL_007b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0080: Unknown result type (might be due to invalid IL or missing references)
			//IL_008a: Unknown result type (might be due to invalid IL or missing references)
			//IL_008b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0090: Unknown result type (might be due to invalid IL or missing references)
			//IL_0095: Unknown result type (might be due to invalid IL or missing references)
			//IL_0096: Unknown result type (might be due to invalid IL or missing references)
			//IL_009c: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
			float num = t * t;
			float num2 = num * t;
			return 0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * num + (-p0 + 3f * p1 - 3f * p2 + p3) * num2);
		}

		/// <summary>
		/// Calculates a position on a cubic Bezier curve for a given interpolation value.
		/// </summary>
		/// <param name="p0">The starting point of the curve.</param>
		/// <param name="p1">The first control point that influences the shape of the curve near the starting point.</param>
		/// <param name="p2">The second control point that influences the shape of the curve near the ending point.</param>
		/// <param name="p3">The ending point of the curve.</param>
		/// <param name="t">The interpolation factor, ranging from 0 (start) to 1 (end), that determines the position along the curve.</param>
		/// <returns>A <see cref="T:UnityEngine.Vector4" /> representing the interpolated position along the Bezier curve.</returns>
		public static Vector4 Bezier(Vector4 p0, Vector4 p1, Vector4 p2, Vector4 p3, float t)
		{
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0043: Unknown result type (might be due to invalid IL or missing references)
			//IL_0048: Unknown result type (might be due to invalid IL or missing references)
			//IL_004f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			//IL_0055: Unknown result type (might be due to invalid IL or missing references)
			float num = 1f - t;
			float num2 = t * t;
			float num3 = num * num;
			float num4 = num3 * num;
			float num5 = num2 * t;
			return num4 * p0 + 3f * num3 * t * p1 + 3f * num * num2 * p2 + num5 * p3;
		}

		/// <summary>
		/// Calculates a position on a cubic Bezier curve for a given interpolation value.
		/// </summary>
		/// <param name="p0">The starting point of the curve.</param>
		/// <param name="p1">The first control point that influences the shape of the curve near the starting point.</param>
		/// <param name="p2">The second control point that influences the shape of the curve near the ending point.</param>
		/// <param name="p3">The ending point of the curve.</param>
		/// <param name="t">The interpolation factor, ranging from 0 (start) to 1 (end), that determines the position along the curve.</param>
		/// <returns>A <see cref="T:UnityEngine.Vector3" /> representing the interpolated position along the Bezier curve.</returns>
		public static Vector3 Bezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
		{
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0043: Unknown result type (might be due to invalid IL or missing references)
			//IL_0048: Unknown result type (might be due to invalid IL or missing references)
			//IL_004f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			//IL_0055: Unknown result type (might be due to invalid IL or missing references)
			float num = 1f - t;
			float num2 = t * t;
			float num3 = num * num;
			float num4 = num3 * num;
			float num5 = num2 * t;
			return num4 * p0 + 3f * num3 * t * p1 + 3f * num * num2 * p2 + num5 * p3;
		}

		/// <summary>
		/// Calculates a position on a cubic Bezier curve for a given interpolation value.
		/// </summary>
		/// <param name="p0">The starting point of the curve.</param>
		/// <param name="p1">The first control point that influences the shape of the curve near the starting point.</param>
		/// <param name="p2">The second control point that influences the shape of the curve near the ending point.</param>
		/// <param name="p3">The ending point of the curve.</param>
		/// <param name="t">The interpolation factor, ranging from 0 (start) to 1 (end), that determines the position along the curve.</param>
		/// <returns>A <see cref="T:UnityEngine.Vector2" /> representing the interpolated position along the Bezier curve.</returns>
		public static Vector2 Bezier(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
		{
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_002e: Unknown result type (might be due to invalid IL or missing references)
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0043: Unknown result type (might be due to invalid IL or missing references)
			//IL_0048: Unknown result type (might be due to invalid IL or missing references)
			//IL_004f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			//IL_0055: Unknown result type (might be due to invalid IL or missing references)
			float num = 1f - t;
			float num2 = t * t;
			float num3 = num * num;
			float num4 = num3 * num;
			float num5 = num2 * t;
			return num4 * p0 + 3f * num3 * t * p1 + 3f * num * num2 * p2 + num5 * p3;
		}

		/// <summary>
		/// Resamples a polyline represented by a set of 3D points into a specified number of evenly spaced points, with optional smoothing.
		/// </summary>
		/// <param name="points">An array of <see cref="T:UnityEngine.Vector3" /> representing the original polyline points to be resampled.</param>
		/// <param name="count">The desired number of points in the resulting resampled polyline.</param>
		/// <param name="smooth">Indicates whether smoothing should be applied using interpolation. Defaults to false.</param>
		/// <param name="solver">
		/// The interpolation function to use for smoothing, if enabled. If null, the default Catmull-Rom interpolation is used.
		/// The function must have the signature: Func(Vector3, Vector3, Vector3, Vector3, float, Vector3).
		/// </param>
		/// <returns>An array of <see cref="T:UnityEngine.Vector3" /> containing the resampled polyline points.</returns>
		/// <remarks>Does not work with <see cref="M:KKAPI.Utilities.Curve.Bezier(UnityEngine.Vector4,UnityEngine.Vector4,UnityEngine.Vector4,UnityEngine.Vector4,System.Single)" /> for <paramref name="solver" /></remarks>
		public static Vector3[] ResamplePoly(Vector3[] points, int count, bool smooth = false, Func<Vector3, Vector3, Vector3, Vector3, float, Vector3> solver = null)
		{
			//IL_0058: Unknown result type (might be due to invalid IL or missing references)
			//IL_005d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0147: Unknown result type (might be due to invalid IL or missing references)
			//IL_0151: Unknown result type (might be due to invalid IL or missing references)
			//IL_0158: Unknown result type (might be due to invalid IL or missing references)
			//IL_015d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0073: Unknown result type (might be due to invalid IL or missing references)
			//IL_0078: Unknown result type (might be due to invalid IL or missing references)
			//IL_007c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0081: Unknown result type (might be due to invalid IL or missing references)
			//IL_0085: Unknown result type (might be due to invalid IL or missing references)
			//IL_008a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0100: Unknown result type (might be due to invalid IL or missing references)
			//IL_0105: Unknown result type (might be due to invalid IL or missing references)
			//IL_010a: Unknown result type (might be due to invalid IL or missing references)
			//IL_010f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0116: Unknown result type (might be due to invalid IL or missing references)
			//IL_011b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0122: Unknown result type (might be due to invalid IL or missing references)
			//IL_0127: Unknown result type (might be due to invalid IL or missing references)
			//IL_009d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0094: Unknown result type (might be due to invalid IL or missing references)
			//IL_012c: Unknown result type (might be due to invalid IL or missing references)
			//IL_012e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0130: Unknown result type (might be due to invalid IL or missing references)
			//IL_0132: Unknown result type (might be due to invalid IL or missing references)
			//IL_0136: Unknown result type (might be due to invalid IL or missing references)
			//IL_013b: Unknown result type (might be due to invalid IL or missing references)
			//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
			//IL_00be: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
			if (points.Length == count)
			{
				return points;
			}
			Vector3[] array = (Vector3[])(object)new Vector3[count];
			float num = (float)(points.Length - 1) / (float)(count - 1);
			if (solver == null)
			{
				solver = CatmullRom;
			}
			for (int i = 0; i < count; i++)
			{
				float num2 = (float)i * num;
				int num3 = Mathf.FloorToInt(num2);
				float num4 = num2 - (float)num3;
				if (num3 >= points.Length - 1)
				{
					array[i] = points[points.Length - 1];
				}
				else if (smooth)
				{
					Vector3 val;
					Vector3 val2;
					Vector3 val3;
					Vector3 val4;
					if (num3 == 0)
					{
						val = points[0];
						val2 = points[0];
						val3 = points[1];
						val4 = ((points.Length > 2) ? points[2] : points[1]);
					}
					else if (num3 >= points.Length - 2)
					{
						val = ((points.Length > 2) ? points[points.Length - 3] : points[points.Length - 2]);
						val2 = points[points.Length - 2];
						val3 = points[points.Length - 1];
						val4 = points[points.Length - 1];
					}
					else
					{
						val = points[num3 - 1];
						val2 = points[num3];
						val3 = points[num3 + 1];
						val4 = points[num3 + 2];
					}
					array[i] = solver.Invoke(val, val2, val3, val4, num4);
				}
				else
				{
					array[i] = Vector3.Lerp(points[num3], points[num3 + 1], num4);
				}
			}
			return array;
		}
	}
	/// <summary>
	/// Represents a smart rectangle that provides advanced manipulation of a rectangle's dimensions and position.
	/// </summary>
	public class SmartRect
	{
		private Rect _animateFrom;

		private Rect _animateTo;

		private float _animationDuration;

		private float _elapsedTime;

		/// <summary>
		/// The initial height of the rectangle.
		/// Used to <see cref="M:KKAPI.Utilities.SmartRect.Reset" /> the rectangle back to its original dimensions.
		/// </summary>
		public readonly float DefaultHeight;

		/// <summary>
		/// The initial width of the rectangle.
		/// Used to <see cref="M:KKAPI.Utilities.SmartRect.Reset" /> the rectangle back to its original dimensions.
		/// </summary>
		public readonly float DefaultWidth;

		/// <summary>
		/// The initial X offset of the rectangle.
		/// </summary>
		public readonly float DefaultX;

		/// <summary>
		/// The initial Y offset of the rectangle.
		/// </summary>
		public readonly float DefaultY;

		private float _moveX;

		private float _moveY;

		private readonly float _offsetX;

		private readonly float _offsetY;

		private Rect _source;

		/// <summary>
		/// Default horizontal offset value. Used if not specified in constructor.
		/// </summary>
		public static float DefaultOffsetX => 20f;

		/// <summary>
		/// Default vertical offset value. Used if not specified in constructor.
		/// </summary>
		public static float DefaultOffsetY => 5f;

		/// <summary>
		/// Gets the horizontal offset applied to the rectangle.
		/// </summary>
		public float OffsetX => _offsetX;

		/// <summary>
		/// Gets the vertical offset applied to the rectangle.
		/// </summary>
		public float OffsetY => _offsetY;

		/// <summary>
		/// Gets or sets the height of the rectangle.
		/// </summary>
		public float Height
		{
			get
			{
				return ((Rect)(ref _source)).height;
			}
			set
			{
				((Rect)(ref _source)).height = value;
				_moveY = value + _offsetY;
			}
		}

		/// <summary>
		/// Gets the total width of the rectangle including the horizontal offset.
		/// </summary>
		public float TotalWidth => Width + _offsetX;

		/// <summary>
		/// Gets the total height of the rectangle including the vertical offset.
		/// </summary>
		public float TotalHeight => Height + _offsetY;

		/// <summary>
		/// Gets or sets the width of the rectangle.
		/// </summary>
		public float Width
		{
			get
			{
				return ((Rect)(ref _source)).width;
			}
			set
			{
				((Rect)(ref _source)).width = value;
				_moveX = value + _offsetX;
			}
		}

		/// <summary>
		/// Gets or sets the X position of the rectangle.
		/// </summary>
		public float X
		{
			get
			{
				return ((Rect)(ref _source)).x;
			}
			set
			{
				((Rect)(ref _source)).x = value;
			}
		}

		/// <summary>
		/// Gets or sets the Y position of the rectangle.
		/// </summary>
		public float Y
		{
			get
			{
				return ((Rect)(ref _source)).y;
			}
			set
			{
				((Rect)(ref _source)).y = value;
			}
		}

		/// <summary>
		/// Occurs when the animation completes.
		/// </summary>
		public event EventHandler OnAnimationComplete;

		/// <summary>
		/// Represents a smart rectangle that provides advanced manipulation of a rectangle's dimensions and position.
		/// </summary>
		/// <param name="src">The default <seealso cref="T:UnityEngine.Rect" /> to use.</param>
		public SmartRect(Rect src)
			: this(src, DefaultOffsetX, DefaultOffsetY)
		{
		}//IL_0001: Unknown result type (might be due to invalid IL or missing references)


		/// <summary>
		/// Represents a smart rectangle that provides advanced manipulation of a rectangle's dimensions and position.
		/// </summary>
		/// <param name="src">The default <seealso cref="T:UnityEngine.Rect" /> to use.</param>
		/// <param name="offX">The offset in pixels towards the X coordinate.</param>
		/// <param name="offY">The offset in pixels towards the Y coordinate.</param>
		public SmartRect(Rect src, float offX, float offY)
		{
			//IL_0023: Unknown result type (might be due to invalid IL or missing references)
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			_source = new Rect(((Rect)(ref src)).x, ((Rect)(ref src)).y, ((Rect)(ref src)).width, ((Rect)(ref src)).height);
			_offsetX = offX;
			_offsetY = offY;
			_moveX = ((Rect)(ref _source)).width + _offsetX;
			_moveY = ((Rect)(ref _source)).height + _offsetY;
			DefaultHeight = ((Rect)(ref src)).height;
			DefaultWidth = ((Rect)(ref src)).width;
			DefaultX = ((Rect)(ref src)).x;
			DefaultY = ((Rect)(ref src)).y;
		}

		/// <inheritdoc cref="M:KKAPI.Utilities.SmartRect.#ctor(UnityEngine.Rect,System.Single,System.Single)" />
		public SmartRect(float x, float y, float width, float height)
			: this(new Rect(x, y, width, height))
		{
		}//IL_0006: Unknown result type (might be due to invalid IL or missing references)


		/// <inheritdoc cref="M:KKAPI.Utilities.SmartRect.#ctor(UnityEngine.Rect,System.Single,System.Single)" />
		public SmartRect(float x, float y, float width, float height, float offX, float offY)
			: this(new Rect(x, y, width, height), offX, offY)
		{
		}//IL_0006: Unknown result type (might be due to invalid IL or missing references)


		/// <summary>
		/// Divides the current width of the rectangle into equal segments for horizontal layout.
		/// Adjusts the width of each segment based on the total number of elements and specified horizontal offsets.
		/// </summary>
		/// <param name="elementCount">The number of elements to divide the rectangle horizontally into.</param>
		public SmartRect BeginHorizontal(int elementCount)
		{
			Width = (Width - _offsetX * (float)(elementCount - 1)) / (float)elementCount;
			return this;
		}

		/// <summary>
		/// Synonymous to <see cref="M:KKAPI.Utilities.SmartRect.ResetX(System.Boolean)" />
		/// </summary>
		public SmartRect EndHorizontal()
		{
			return ResetX();
		}

		/// <summary>
		/// Moves the SmartRect by the specified vector values.
		/// </summary>
		/// <param name="vec">A <see cref="T:UnityEngine.Vector2" /> specifying the change in X and Y coordinates.</param>
		/// <returns>The updated <see cref="T:KKAPI.Utilities.SmartRect" /> after applying the movement.</returns>
		public SmartRect Move(Vector2 vec)
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			ref Rect source = ref _source;
			((Rect)(ref source)).x = ((Rect)(ref source)).x + vec.x;
			ref Rect source2 = ref _source;
			((Rect)(ref source2)).y = ((Rect)(ref source2)).y + vec.y;
			return this;
		}

		/// <summary>
		/// Moves the rectangle by the specified x and y offsets and returns the updated <see cref="T:KKAPI.Utilities.SmartRect" />.
		/// </summary>
		/// <param name="x">The offset to move the rectangle along the x-axis.</param>
		/// <param name="y">The offset to move the rectangle along the y-axis.</param>
		/// <returns>The updated <see cref="T:KKAPI.Utilities.SmartRect" /> after being moved.</returns>
		public SmartRect Move(int x, int y)
		{
			ref Rect source = ref _source;
			((Rect)(ref source)).x = ((Rect)(ref source)).x + (float)x;
			ref Rect source2 = ref _source;
			((Rect)(ref source2)).y = ((Rect)(ref source2)).y + (float)y;
			return this;
		}

		/// <summary>
		/// Moves the rectangle's X position by the specified offset and adjusts its width accordingly.
		/// </summary>
		/// <param name="off">The offset value to move the rectangle's X position.</param>
		public SmartRect MoveOffsetX(float off)
		{
			ref Rect source = ref _source;
			((Rect)(ref source)).x = ((Rect)(ref source)).x + off;
			ref Rect source2 = ref _source;
			((Rect)(ref source2)).width = ((Rect)(ref source2)).width - off;
			return this;
		}

		/// <summary>
		/// Adjusts the Y position and height of the smart rectangle by the specified offset.
		/// </summary>
		/// <param name="off">The offset to apply to the Y position and height.</param>
		public SmartRect MoveOffsetY(float off)
		{
			ref Rect source = ref _source;
			((Rect)(ref source)).y = ((Rect)(ref source)).y + off;
			ref Rect source2 = ref _source;
			((Rect)(ref source2)).height = ((Rect)(ref source2)).height - off;
			return this;
		}

		/// <summary>
		/// Adjusts the X position of the current rectangle to align with the right edge of the specified rectangle, taking into account the given width.
		/// </summary>
		/// <param name="box">The rectangle to align with.</param>
		/// <param name="width">The width to use for alignment.</param>
		public SmartRect MoveToEndX(Rect box, float width)
		{
			ref Rect source = ref _source;
			((Rect)(ref source)).x = ((Rect)(ref source)).x + (((Rect)(ref box)).x + ((Rect)(ref box)).width - ((Rect)(ref _source)).x - width);
			return this;
		}

		/// <summary>
		/// Moves the Y position of the rectangle represented by the current <see cref="T:KKAPI.Utilities.SmartRect" /> instance
		/// to the bottom of the specified 'box' plus the specified 'height'.
		/// </summary>
		/// <param name="box">The reference rectangle used to determine the new Y position.</param>
		/// <param name="height">The height to be considered when moving to the end.</param>
		public SmartRect MoveToEndY(Rect box, float height)
		{
			ref Rect source = ref _source;
			((Rect)(ref source)).y = ((Rect)(ref source)).y + (((Rect)(ref box)).y + ((Rect)(ref box)).height - ((Rect)(ref _source)).y - height);
			return this;
		}

		/// <summary>
		/// Moves the rectangle horizontally by a predefined offset and returns the updated <see cref="T:KKAPI.Utilities.SmartRect" /> instance.
		/// </summary>
		/// <returns>The updated <see cref="T:KKAPI.Utilities.SmartRect" /> instance.</returns>
		public SmartRect MoveX()
		{
			ref Rect source = ref _source;
			((Rect)(ref source)).x = ((Rect)(ref source)).x + _moveX;
			return this;
		}

		/// <summary>
		/// Moves the rectangle along the X-axis by the specified offset and optionally considers its width during the move.
		/// </summary>
		/// <param name="off">The offset by which to move the rectangle along the X-axis.</param>
		/// <param name="considerWidth">Determines whether the rectangle's width should be added to the offset.</param>
		/// <returns>The current instance of <see cref="T:KKAPI.Utilities.SmartRect" /> after applying the movement.</returns>
		public SmartRect MoveX(float off, bool considerWidth = false)
		{
			ref Rect source = ref _source;
			((Rect)(ref source)).x = ((Rect)(ref source)).x + off;
			if (considerWidth)
			{
				ref Rect source2 = ref _source;
				((Rect)(ref source2)).x = ((Rect)(ref source2)).x + ((Rect)(ref _source)).width;
			}
			return this;
		}

		/// <summary>
		/// Moves the <seealso cref="T:KKAPI.Utilities.SmartRect" /> by it's own height.
		/// </summary>
		public SmartRect MoveY()
		{
			ref Rect source = ref _source;
			((Rect)(ref source)).y = ((Rect)(ref source)).y + _moveY;
			return this;
		}

		/// <summary>
		/// Moves the <seealso cref="T:KKAPI.Utilities.SmartRect" /> by a specified offset.
		/// </summary>
		/// <param name="offset">The amount to move the <seealso cref="T:KKAPI.Utilities.SmartRect" /> by.</param>
		/// <param name="considerHeight">If true will also move the <seealso cref="T:KKAPI.Utilities.SmartRect" /> by its own height, else only by <paramref name="offset" /></param>
		public SmartRect MoveY(float offset, bool considerHeight = false)
		{
			ref Rect source = ref _source;
			((Rect)(ref source)).y = ((Rect)(ref source)).y + offset;
			if (considerHeight)
			{
				ref Rect source2 = ref _source;
				((Rect)(ref source2)).y = ((Rect)(ref source2)).y + ((Rect)(ref _source)).height;
			}
			return this;
		}

		/// <summary>
		/// Sets the width of the rectangle.
		/// </summary>
		/// <returns>The current instance of <see cref="T:KKAPI.Utilities.SmartRect" /> to allow method chaining.</returns>
		public SmartRect SetWidth(float width)
		{
			((Rect)(ref _source)).width = width;
			return this;
		}

		/// <summary>
		/// Sets the height of the rectangle.
		/// </summary>
		/// <returns>The current instance of <see cref="T:KKAPI.Utilities.SmartRect" /> to allow method chaining.</returns>
		public SmartRect SetHeight(float height)
		{
			((Rect)(ref _source)).height = height;
			return this;
		}

		/// <summary>
		/// Sets the width of the rectangle such that its right edge aligns with the specified x-coordinate.
		/// </summary>
		/// <param name="x">The x-coordinate to which the right edge of the rectangle should align.</param>
		/// <returns>The current instance of <see cref="T:KKAPI.Utilities.SmartRect" /> to allow method chaining.</returns>
		public SmartRect WidthToEnd(float x)
		{
			((Rect)(ref _source)).width = x - ((Rect)(ref _source)).x;
			return this;
		}

		/// <summary>
		/// Sets the height of the rectangle such that its bottom edge aligns with the specified y-coordinate.
		/// </summary>
		/// <param name="y">The y-coordinate to which the bottom edge of the rectangle should align.</param>
		/// <returns>The current instance of <see cref="T:KKAPI.Utilities.SmartRect" /> to allow method chaining.</returns>
		public SmartRect HeightToEnd(float y)
		{
			((Rect)(ref _source)).height = y - ((Rect)(ref _source)).y;
			return this;
		}

		/// <summary>
		/// Updates the animation of the rectangle independently using a provided solver function based on progress.
		/// </summary>
		/// <param name="solver">A function that takes progress (a value between 0 and 1) and returns a vector where the y-component determines the animation factor.</param>
		/// <returns>
		/// A boolean indicating whether the animation is still in progress.
		/// Returns <c>true</c> if the animation is ongoing, <c>false</c> if the animation has completed.
		/// </returns>
		public bool UpdateAnimationIndependent(Func<float, Vector2> solver)
		{
			//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
			//IL_01f8: Unknown result type (might be due to invalid IL or missing references)
			//IL_01fd: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
			//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
			if (_animationDuration == 0f)
			{
				return false;
			}
			float num = ((Rect)(ref _animateTo)).x - ((Rect)(ref _source)).x;
			float num2 = ((Rect)(ref _animateTo)).y - ((Rect)(ref _source)).y;
			float num3 = ((Rect)(ref _animateTo)).width - ((Rect)(ref _source)).width;
			float num4 = ((Rect)(ref _animateTo)).height - ((Rect)(ref _source)).height;
			if (Mathf.Abs(num) <= 0.01f && Mathf.Abs(num2) <= 0.01f && Mathf.Abs(num3) <= 0.01f && Mathf.Abs(num4) <= 0.01f)
			{
				_source = _animateTo;
				_animationDuration = 0f;
				_elapsedTime = 0f;
				this.OnAnimationComplete?.Invoke(this, null);
				return false;
			}
			float num5 = Mathf.Clamp01(_elapsedTime / _animationDuration);
			float y = solver(num5).y;
			((Rect)(ref _source)).x = Mathf.Ceil(y * (((Rect)(ref _animateTo)).x - ((Rect)(ref _animateFrom)).x) + ((Rect)(ref _animateFrom)).x);
			((Rect)(ref _source)).y = Mathf.Ceil(y * (((Rect)(ref _animateTo)).y - ((Rect)(ref _animateFrom)).y) + ((Rect)(ref _animateFrom)).y);
			((Rect)(ref _source)).width = Mathf.Ceil(y * (((Rect)(ref _animateTo)).width - ((Rect)(ref _animateFrom)).width) + ((Rect)(ref _animateFrom)).width);
			((Rect)(ref _source)).height = Mathf.Ceil(y * (((Rect)(ref _animateTo)).height - ((Rect)(ref _animateFrom)).height) + ((Rect)(ref _animateFrom)).height);
			_elapsedTime += Time.deltaTime;
			bool flag = num5 < 1f;
			if (!flag)
			{
				_source = _animateTo;
				_elapsedTime = 0f;
				_animationDuration = 0f;
				this.OnAnimationComplete?.Invoke(this, null);
			}
			return flag;
		}

		/// <summary>
		/// Sets the starting and target rectangles, along with the duration for an animation.
		/// </summary>
		/// <param name="from">The starting <see cref="T:UnityEngine.Rect" /> of the animation.</param>
		/// <param name="to">The target <see cref="T:UnityEngine.Rect" /> to animate to.</param>
		/// <param name="duration">The duration of the animation in seconds.</param>
		/// <returns>The current instance of <see cref="T:KKAPI.Utilities.SmartRect" /> to allow method chaining.</returns>
		public SmartRect SetAnimation(Rect from, Rect to, float duration)
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Unknown result type (might be due to invalid IL or missing references)
			_elapsedTime = 0f;
			_animateFrom = from;
			_animateTo = to;
			_source = from;
			_animationDuration = duration;
			return this;
		}

		/// <summary>
		/// Sets the target rectangle and duration for an animation.
		/// </summary>
		/// <param name="to">The target <see cref="T:UnityEngine.Rect" /> to animate to.</param>
		/// <param name="duration">The duration of the animation in seconds.</param>
		/// <returns>The current instance of <see cref="T:KKAPI.Utilities.SmartRect" /> to allow method chaining.</returns>
		public SmartRect SetAnimateTo(Rect to, float duration)
		{
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			//IL_0019: Unknown result type (might be due to invalid IL or missing references)
			_elapsedTime = 0f;
			_animateFrom = _source;
			_animateTo = to;
			_animationDuration = duration;
			return this;
		}

		/// <summary>
		/// Moves to the next column by shifting the rectangle horizontally by a predefined offset.
		/// </summary>
		/// <returns>An updated instance of <see cref="T:KKAPI.Utilities.SmartRect" /> representing the next column.</returns>
		public SmartRect NextColumn()
		{
			MoveX();
			return this;
		}

		/// <summary>
		/// Creates a new <see cref="T:KKAPI.Utilities.SmartRect" /> instance by adjusting the X-coordinate based on the specified column index.
		/// </summary>
		/// <param name="col">The column index used to calculate the horizontal offset. Must be a non-negative integer.</param>
		/// <returns>A new <see cref="T:KKAPI.Utilities.SmartRect" /> with the adjusted X-coordinate, while retaining the original Y-coordinate, width, and height.</returns>
		public SmartRect Col(int col)
		{
			return new SmartRect(((Rect)(ref _source)).x + _moveX * (float)col, ((Rect)(ref _source)).y, ((Rect)(ref _source)).width, ((Rect)(ref _source)).height);
		}

		/// <summary>
		/// Creates a new <see cref="T:KKAPI.Utilities.SmartRect" /> instance representing a specific row, offset vertically by the specified row index.
		/// </summary>
		/// <param name="row">The zero-based index of the row to calculate. Must be a non-negative integer.</param>
		/// <returns>A new <see cref="T:KKAPI.Utilities.SmartRect" /> with the same width and height as the source, but offset vertically by the row index.</returns>
		public SmartRect Row(int row)
		{
			return new SmartRect(((Rect)(ref _source)).x, ((Rect)(ref _source)).y + _moveY * (float)row, ((Rect)(ref _source)).width, ((Rect)(ref _source)).height);
		}

		/// <summary>
		/// Moves the rectangle to the next row, optionally resetting the column position.
		/// </summary>
		/// <param name="resetColumn">Indicates whether the column position should be reset to the default X position.</param>
		/// <returns>The updated instance of <see cref="T:KKAPI.Utilities.SmartRect" /> after moving to the next row.</returns>
		public SmartRect NextRow(bool resetColumn = true)
		{
			if (resetColumn)
			{
				((Rect)(ref _source)).x = DefaultX;
			}
			MoveY();
			return this;
		}

		/// <summary>
		/// Resets the <see cref="T:KKAPI.Utilities.SmartRect" /> to its default position and dimensions.
		/// </summary>
		public SmartRect Reset()
		{
			((Rect)(ref _source)).x = DefaultX;
			((Rect)(ref _source)).y = DefaultY;
			Height = DefaultHeight;
			Width = DefaultWidth;
			return this;
		}

		/// <summary>
		/// Resets the x-coordinate of the rectangle to its default value.
		/// Optionally resets the width to its default value.
		/// </summary>
		/// <param name="includeWidth">If true, the width will also be reset to its default value.</param>
		public SmartRect ResetX(bool includeWidth = true)
		{
			((Rect)(ref _source)).x = DefaultX;
			if (includeWidth)
			{
				((Rect)(ref _source)).width = DefaultWidth;
			}
			return this;
		}

		/// <summary>
		/// Resets the y-coordinate of the rectangle to its default value.
		/// Optionally resets the height to its default value.
		/// </summary>
		/// <param name="includeHeight">If true, the height will also be reset to its default value.</param>
		public SmartRect ResetY(bool includeHeight = false)
		{
			((Rect)(ref _source)).y = DefaultY;
			if (includeHeight)
			{
				((Rect)(ref _source)).height = DefaultHeight;
			}
			return this;
		}

		/// <summary>
		/// Converts the current <see cref="T:KKAPI.Utilities.SmartRect" /> instance into a Rect object.
		/// </summary>
		/// <returns>A Rect object representing the current <see cref="T:KKAPI.Utilities.SmartRect" />.</returns>
		public Rect ToRect()
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return _source;
		}

		/// <summary>
		/// Defines an implicit conversion from a <see cref="T:KKAPI.Utilities.SmartRect" /> instance to a UnityEngine.Rect instance.
		/// </summary>
		/// <param name="r">The <see cref="T:KKAPI.Utilities.SmartRect" /> instance to convert.</param>
		/// <returns>A Rect instance representing the same dimensions and position as the <see cref="T:KKAPI.Utilities.SmartRect" />.</returns>
		public static implicit operator Rect(SmartRect r)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			return r._source;
		}
	}
	/// <summary>
	/// Provides functionality for displaying system file dialogs to allow users to select files or folders.
	/// </summary>
	/// <remarks>The <see cref="T:KKAPI.Utilities.SystemFileDialog" /> class includes methods and enumerations for customizing
	/// the behavior and appearance of file dialogs, such as specifying filters, enabling multi-selection, and
	/// controlling whether folders or files can be selected. It is designed to simplify interaction with native file
	/// dialog functionality.</remarks>
	public class SystemFileDialog
	{
		/// <summary>
		/// Specifies options for the file open and save dialogs.
		/// This enumeration is used to modify the behavior and appearance of the dialogs.
		/// </summary>
		[Flags]
		public enum FOS : uint
		{
			/// <summary>
			/// Prompts the user for confirmation if attempting to overwrite an existing file.
			/// </summary>
			OVERWRITEPROMPT = 2u,
			/// <summary>
			/// Specifies that the file dialog restricts the selectable file types
			/// strictly to those explicitly specified by the filter.
			/// </summary>
			STRICTFILETYPES = 4u,
			/// <summary>
			/// Prevents the file dialog from changing the current working directory to the directory containing the selected file.
			/// </summary>
			NOCHANGEDIR = 8u,
			/// <summary>
			/// Configures the file dialog to allow users to select folders instead of files.
			/// </summary>
			PICKFOLDERS = 0x20u,
			/// <summary>
			/// Ensures that only file system items are displayed in the dialog, even if the default behavior allows non-file system items.
			/// </summary>
			FORCEFILESYSTEM = 0x40u,
			/// <summary>
			/// Includes all non-storage items, such as virtual or non-file objects, in the selection scope.
			/// </summary>
			ALLNONSTORAGEITEMS = 0x80u,
			/// <summary>
			/// Disables file or folder validation. Allows the user to select items that may not pass standard validation checks.
			/// </summary>
			NOVALIDATE = 0x100u,
			/// <summary>
			/// Allows the selection of multiple files or folders in the dialog.
			/// </summary>
			ALLOWMULTISELECT = 0x200u,
			/// <summary>
			/// Ensures that the specified path exists before allowing the operation to proceed.
			/// </summary>
			PATHMUSTEXIST = 0x800u,
			/// <summary>
			/// Ensures that the file selected by the user in the dialog box exists.
			/// If the specified file is not found, the dialog box will display an error message.
			/// </summary>
			FILEMUSTEXIST = 0x1000u,
			/// <summary>
			/// Prompts the user for confirmation to create a file if the specified file does not exist.
			/// </summary>
			CREATEPROMPT = 0x2000u,
			/// <summary>
			/// Indicates support for showing network share-aware options in the file dialog.
			/// </summary>
			SHAREAWARE = 0x4000u,
			/// <summary>
			/// Ensures that the file returned from the dialog cannot have the read-only attribute set.
			/// </summary>
			NOREADONLYRETURN = 0x8000u,
			/// <summary>
			/// Prevents creation of a test file during the file dialog operation.
			/// </summary>
			NOTESTFILECREATE = 0x10000u,
			/// <summary>
			/// Hides the "Recent Places" from the navigation pane in the file dialog.
			/// </summary>
			HIDEMRUPLACES = 0x20000u,
			/// <summary>
			/// Hides the pinned places section in the file dialog.
			/// </summary>
			HIDEPINNEDPLACES = 0x40000u,
			/// <summary>
			/// Specifies that the file dialog should not return shortcuts or links to files, but instead directly resolve and return the actual target file or folder.
			/// </summary>
			NODEREFERENCELINKS = 0x100000u,
			/// <summary>
			/// Indicates that the OK button in the file dialog will not be enabled until
			/// the user interacts with a required element within the dialog.
			/// </summary>
			OKBUTTONNEEDSINTERACTION = 0x200000u,
			/// <summary>
			/// Prevents the item from being added to the recent documents list.
			/// </summary>
			DONTADDTORECENT = 0x2000000u,
			/// <summary>
			/// Forces the file dialog to display hidden and system files, overriding the user's folder option preferences.
			/// </summary>
			FORCESHOWHIDDEN = 0x10000000u,
			/// <summary>
			/// Enables the default non-mini mode appearance for the file dialog, overriding a compact or simplified interface.
			/// </summary>
			DEFAULTNOMINIMODE = 0x20000000u,
			/// <summary>
			/// Forces the file dialog to display the preview pane, preventing the user from turning it off.
			/// </summary>
			FORCEPREVIEWPANEON = 0x40000000u,
			/// <summary>
			/// Specifies that the file dialog should support selecting items that can be streamed.
			/// </summary>
			SUPPORTSTREAMABLEITEMS = 0x80000000u
		}

		[DllImport("KKSAPI.NativeHelper.dll", CharSet = CharSet.Unicode)]
		private static extern bool ShowDialog([MarshalAs(UnmanagedType.LPWStr)] string title, [MarshalAs(UnmanagedType.LPWStr)] string initialPath, StringBuilder outPath, uint fos, [MarshalAs(UnmanagedType.LPWStr)] string filter);

		/// <summary>
		/// Displays a system file dialog to allow the user to select a file or folder.
		/// </summary>
		/// <param name="title">
		/// The title of the dialog. If null or empty, a default title will be used based on the specified flags.
		/// </param>
		/// <param name="path">
		/// The initial directory or file path that the dialog will display when opened.
		/// </param>
		/// <param name="result">
		/// Output parameter receiving the path to the selected file or folder.
		/// </param>
		/// <param name="fos">
		/// Optional flags from the <see cref="T:KKAPI.Utilities.SystemFileDialog.FOS" /> enumeration that determine the behavior and appearance of the dialog.
		/// </param>
		/// <param name="filter">
		/// The file type filter string (e.g., "All Files|*.*" or "All Images|*.jpg;*.png;*.jpeg;*.bmp|Text Files|*.txt") used to restrict the types of files shown in the dialog.
		/// Defaults to "All Files|*.*".
		/// </param>
		/// <returns>
		/// True if the user selected a file or folder, otherwise false.
		/// </returns>
		public static bool ShowDialog(string title, string path, out string result, FOS fos = (FOS)0u, string filter = "All Files|*.*")
		{
			if (string.IsNullOrEmpty(title))
			{
				title = (((fos & FOS.PICKFOLDERS) != 0) ? "Select Folder..." : (((fos & FOS.OVERWRITEPROMPT) == 0 && (fos & FOS.CREATEPROMPT) == 0) ? "Open File..." : "Save as..."));
			}
			StringBuilder stringBuilder = new StringBuilder(32767);
			bool result2 = ShowDialog(title, path, stringBuilder, (uint)fos, filter);
			result = stringBuilder.ToString();
			return result2;
		}
	}
	/// <summary>
	/// Represents a method that handles tablet input events by processing an array of data packets.
	/// </summary>
	public delegate void TabletEvent(Packet[] packets);
	/// <summary>
	/// Manages tablet input events and subscriptions.
	/// </summary>
	/// <remarks>
	/// The TabletManager class is responsible for overseeing the handling of tablet input events and enabling
	/// event subscriptions for external components. It ensures a singleton instance exists and facilitates
	/// subscribing and unsubscribing of handlers to process tablet data packets.
	/// </remarks>
	public class TabletManager : MonoBehaviour
	{
		private static GameObject _instance;

		private static readonly object _lock = new object();

		private readonly Tablet _tablet = new Tablet();

		private readonly List<TabletEvent> _subscribers = new List<TabletEvent>();

		private bool _isPolling;

		private static TabletManager instance
		{
			get
			{
				//IL_003a: Unknown result type (might be due to invalid IL or missing references)
				//IL_003f: Unknown result type (might be due to invalid IL or missing references)
				//IL_004c: Expected O, but got Unknown
				if ((Object)(object)_instance != (Object)null)
				{
					return _instance.GetComponent<TabletManager>();
				}
				lock (_lock)
				{
					if ((Object)(object)_instance == (Object)null)
					{
						_instance = new GameObject("TabletManager")
						{
							hideFlags = (HideFlags)61
						};
						_instance.AddComponent<TabletManager>();
						Object.DontDestroyOnLoad((Object)(object)_instance);
					}
				}
				return _instance.GetComponent<TabletManager>();
			}
		}

		/// <inheritdoc cref="P:KKAPI.Tablet.MaxPressure" />
		public static uint MaxPressure => instance._tablet.MaxPressure;

		/// <inheritdoc cref="P:KKAPI.Tablet.IsInitialized" />
		public static bool IsAvailable => instance._tablet.IsInitialized;

		private TabletManager()
		{
		}

		/// <summary>
		/// Registers a handler to receive tablet event notifications.
		/// </summary>
		/// <param name="handler">The delegate to subscribe. If <see langword="null" />, no action is taken.</param>
		/// <remarks>
		/// <para>
		/// When the first subscriber is added, tablet polling is automatically started.
		/// </para>
		/// <para>
		/// This method is thread-safe. Duplicate subscriptions are allowed and will result
		/// in the handler being invoked multiple times per event.
		/// </para>
		/// </remarks>
		/// <seealso cref="M:KKAPI.Utilities.TabletManager.Unsubscribe(KKAPI.Utilities.TabletEvent)" />
		public static void Subscribe(TabletEvent handler)
		{
			lock (_lock)
			{
				if (handler != null)
				{
					instance._subscribers.Add(handler);
				}
				if (!instance._isPolling && instance._subscribers.Count > 0)
				{
					instance.StartPolling();
				}
			}
		}

		/// <summary>
		/// Removes a handler from tablet event notifications.
		/// </summary>
		/// <param name="handler">The delegate to unsubscribe. If <see langword="null" />, no action is taken.</param>
		/// <remarks>
		/// <para>
		/// When the last subscriber is removed, tablet polling is automatically stopped to
		/// conserve resources.
		/// </para>
		/// <para>
		/// This method is thread-safe.
		/// </para>
		/// </remarks>
		public static void Unsubscribe(TabletEvent handler)
		{
			lock (_lock)
			{
				if (handler != null)
				{
					instance._subscribers.Remove(handler);
				}
				if (instance._subscribers.Count == 0)
				{
					instance.StopPolling();
				}
			}
		}

		private void FixedUpdate()
		{
			if (_tablet.IsInitialized && _isPolling)
			{
				PollTablet();
			}
		}

		private void StartPolling()
		{
			lock (_lock)
			{
				if (_tablet.IsInitialized || _tablet.Initialize(new lcOut(0, 0, 5000, 5000)))
				{
					_isPolling = true;
				}
			}
		}

		private void StopPolling()
		{
			lock (_lock)
			{
				_isPolling = false;
				_tablet.Dispose();
			}
		}

		private void PollTablet()
		{
			if (!_tablet.QueryMulti(out var data))
			{
				return;
			}
			lock (_lock)
			{
				foreach (TabletEvent subscriber in _subscribers)
				{
					try
					{
						subscriber(data);
					}
					catch (Exception arg)
					{
						Debug.LogError((object)$"Subscriber crash! Removing subscriber {subscriber?.GetType().FullName} because of exception: {arg}");
						Unsubscribe(subscriber);
						break;
					}
				}
			}
		}

		private void OnApplicationFocus(bool hasFocus)
		{
			if (_tablet.IsInitialized && !hasFocus)
			{
				_tablet.Dispose();
			}
			else if (!_tablet.IsInitialized && hasFocus)
			{
				_tablet.Initialize(new lcOut(0, 0, 5000, 5000));
			}
		}
	}
	/// <summary>
	/// Tool for identifying likely file extension for byte arrays representing images.
	/// </summary>
	public static class ImageTypeIdentifier
	{
		private static readonly Dictionary<string, byte[][]> patterns = new Dictionary<string, byte[][]>
		{
			{
				"png",
				new byte[1][] { new byte[8] { 137, 80, 78, 71, 13, 10, 26, 10 } }
			},
			{
				"jpg",
				new byte[3][]
				{
					new byte[3] { 255, 216, 255 },
					new byte[12]
					{
						0, 0, 0, 12, 106, 80, 32, 32, 13, 10,
						135, 10
					},
					new byte[4] { 255, 79, 255, 81 }
				}
			},
			{
				"webp",
				new byte[1][] { new byte[4] { 82, 73, 70, 70 } }
			},
			{
				"bmp",
				new byte[1][] { new byte[2] { 66, 77 } }
			},
			{
				"gif",
				new byte[2][]
				{
					new byte[6] { 71, 73, 70, 56, 55, 97 },
					new byte[6] { 71, 73, 70, 56, 57, 97 }
				}
			},
			{
				"avif",
				new byte[2][]
				{
					new byte[12]
					{
						0, 0, 0, 28, 102, 116, 121, 112, 97, 118,
						105, 102
					},
					new byte[12]
					{
						0, 0, 0, 32, 102, 116, 121, 112, 97, 118,
						105, 102
					}
				}
			},
			{
				"tif",
				new byte[4][]
				{
					new byte[4] { 73, 73, 42, 0 },
					new byte[4] { 77, 77, 0, 42 },
					new byte[4] { 73, 73, 43, 0 },
					new byte[4] { 77, 77, 0, 43 }
				}
			}
		};

		/// <summary>
		/// Identify the file extension of a byte array representing an image.
		/// Returns "bin" by default if the array is shorter than 20 bytes, or identification is unsuccessful.
		/// </summary>
		/// <param name="bytes">Byte array representing the image</param>
		/// <param name="defReturn">Default return value if identification is unsuccessful</param>
		/// <returns>The identified lowercase file extension</returns>
		public static string Identify(byte[] bytes, string defReturn = "bin")
		{
			if (bytes == null || bytes.Length < 20)
			{
				return defReturn;
			}
			foreach (KeyValuePair<string, byte[][]> pattern in patterns)
			{
				byte[][] value = pattern.Value;
				foreach (byte[] array in value)
				{
					bool flag = true;
					for (int j = 0; j < array.Length; j++)
					{
						if (bytes[j] != array[j])
						{
							flag = false;
							break;
						}
					}
					if (flag)
					{
						return pattern.Key;
					}
				}
			}
			return defReturn;
		}
	}
	/// <summary>
	/// Class that behaves like a Dictonary[TKey,TValue].
	/// Keys are held by weak reference; if a key is deleted by the GC, the Key-Value of that key is deleted.
	/// </summary>
	internal class WeakKeyDictionary<TKey, TValue> where TKey : class
	{
		private readonly Dictionary<object, TValue> _dict = new Dictionary<object, TValue>(new WeakKeyComperer<object>());

		private int _cleanFrame;

		public TValue this[TKey key]
		{
			get
			{
				return _dict[key];
			}
			set
			{
				SometimesSweepDeadValues();
				_dict[new WeakKey<TKey>(key)] = value;
			}
		}

		public void Add(TKey key, TValue value)
		{
			SometimesSweepDeadValues();
			_dict.Add(new WeakKey<TKey>(key), value);
		}

		public bool Remove(TKey key)
		{
			SometimesSweepDeadValues();
			return _dict.Remove(key);
		}

		public bool TryGetValue(TKey key, out TValue value)
		{
			return _dict.TryGetValue(key, out value);
		}

		private void SometimesSweepDeadValues()
		{
			if (_cleanFrame == Time.frameCount)
			{
				return;
			}
			_cleanFrame = Time.frameCount;
			List<object> list = new List<object>();
			foreach (KeyValuePair<object, TValue> item in _dict)
			{
				WeakKey<TKey> weakKey = (WeakKey<TKey>)item.Key;
				if (!weakKey.IsAlive)
				{
					list.Add(weakKey);
				}
			}
			for (int i = 0; i < list.Count; i++)
			{
				_dict.Remove(list[i]);
			}
		}

		public bool ContainsKey(TKey key)
		{
			return _dict.ContainsKey(key);
		}

		public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
		{
			List<object> deads = new List<object>();
			_cleanFrame = Time.frameCount;
			foreach (KeyValuePair<object, TValue> item in _dict)
			{
				WeakKey<TKey> weakKey = (WeakKey<TKey>)item.Key;
				TKey target = weakKey.Target;
				if (target != null)
				{
					yield return new KeyValuePair<TKey, TValue>(target, item.Value);
				}
				else
				{
					deads.Add(weakKey);
				}
			}
			for (int i = 0; i < deads.Count; i++)
			{
				_dict.Remove(deads[i]);
			}
		}
	}
	/// <summary>
	/// A class that behaves as a dictionary key.
	/// Keys are held by weak reference.
	/// </summary>
	internal class WeakKey<TKey> where TKey : class
	{
		private WeakReference _ref;

		private int _hash;

		public bool IsAlive => _ref.IsAlive;

		public TKey Target => (TKey)_ref.Target;

		public WeakKey(TKey key)
		{
			if (key == null)
			{
				throw new ArgumentNullException("key");
			}
			_ref = new WeakReference(key);
			_hash = key.GetHashCode();
		}

		public override bool Equals(object obj)
		{
			if (obj == null || obj.GetHashCode() != _hash)
			{
				return false;
			}
			if (obj is TKey)
			{
				return _ref.Target == obj;
			}
			if (obj is WeakKey<TKey>)
			{
				WeakKey<TKey> weakKey = (WeakKey<TKey>)obj;
				object target = _ref.Target;
				object target2 = weakKey._ref.Target;
				bool flag = target != null;
				bool flag2 = target2 != null;
				if (flag != flag2)
				{
					return false;
				}
				if (flag)
				{
					return target == target2;
				}
				return this == obj;
			}
			return false;
		}

		public override int GetHashCode()
		{
			return _hash;
		}
	}
	internal class WeakKeyComperer<TKey> : IEqualityComparer<object> where TKey : class
	{
		/// <summary>
		/// Determine whether the objects are the same.
		/// Accepts TKey and WeakKey[TKey] as arguments.
		/// </summary>
		/// <param name="x"></param>
		/// <param name="y"></param>
		/// <returns></returns>
		public new bool Equals(object x, object y)
		{
			if (y is WeakKey<TKey>)
			{
				return y.Equals(x);
			}
			return x.Equals(y);
		}

		public int GetHashCode(object obj)
		{
			return obj.GetHashCode();
		}
	}
	/// <summary>
	/// Dropdown control for use in GUILayout areas and windows. Keep the instance and call Show on it to draw it inside OnGUI.
	/// Remember to call `DrawDropdownIfOpen` at the very end of the OnGUI area/window to actually display the dropdown list if it's open.
	/// Only one dropdown list can be open globally. If a new dropdown is opened, all others are closed without changing the selected index.
	/// </summary>
	public class ImguiComboBox
	{
		private static ImguiComboBox _visibleBox;

		private Vector2 _scrollPosition = Vector2.zero;

		private GUIContent[] _cachedContents;

		private int _newIndex;

		private bool _wasChanged;

		private Action<int> _onIndexChanged;

		private int _selectedItem;

		private Vector2 _dropdownLocation;

		private Rect _outerRectScreen;

		private Rect _innerRect;

		/// <summary>
		/// Show a button that when clicked opens a dropdown list. Returns new index if user selected a different option, or the old index.
		/// Warning: The list itself is not drawn here, you have to call DrawDropdownIfOpen at the end of your GUILayout area/window.
		/// </summary>
		/// <param name="selectedIndex">Currently selected item from the content list. It will be shown on the button.</param>
		/// <param name="listContent">All items shown in the dropdown list when it is open.</param>
		/// <param name="windowYmax">How low the dropdown can reach. Used to prevent the dropdown from extending off-screen. Set it to the GUILayout.Window rect yMax value.</param>
		/// <param name="listStyle">Optional style of list buttons. By default the standard button style is used.</param>
		public int Show(int selectedIndex, GUIContent[] listContent, int windowYmax = int.MaxValue, GUIStyle listStyle = null)
		{
			GUIContent selectedContent = ((selectedIndex >= 0 && selectedIndex < listContent.Length) ? listContent[selectedIndex] : null);
			Show(selectedContent, () => listContent, delegate(int i)
			{
				_newIndex = i;
				_wasChanged = true;
			}, windowYmax, listStyle);
			if (_wasChanged)
			{
				GUI.changed = true;
				_wasChanged = false;
				return _newIndex;
			}
			return selectedIndex;
		}

		/// <summary>
		/// Show a button that when clicked opens a dropdown list.
		/// Warning: The list itself is not drawn here, you have to call DrawDropdownIfOpen at the end of your GUILayout area/window.
		/// </summary>
		/// <param name="selectedContent">Content shown on the button. It will also be selected in the dropdown list if it exists.</param>
		/// <param name="getListContent">Called once to get the list contents when the button is clicked. It should return contents of the dropdown list, including <paramref name="selectedContent" />.</param>
		/// <param name="onIndexChanged">Called when user selects a new item</param>
		/// <param name="windowYmax"></param>
		/// <param name="listStyle"></param>
		public void Show(GUIContent selectedContent, Func<GUIContent[]> getListContent, Action<int> onIndexChanged, int windowYmax = int.MaxValue, GUIStyle listStyle = null)
		{
			//IL_005b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0060: Unknown result type (might be due to invalid IL or missing references)
			//IL_0072: Unknown result type (might be due to invalid IL or missing references)
			//IL_0077: Unknown result type (might be due to invalid IL or missing references)
			//IL_0080: Unknown result type (might be due to invalid IL or missing references)
			//IL_0086: Invalid comparison between Unknown and I4
			//IL_009f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0098: Unknown result type (might be due to invalid IL or missing references)
			//IL_009d: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
			//IL_010f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0114: Unknown result type (might be due to invalid IL or missing references)
			//IL_0119: Unknown result type (might be due to invalid IL or missing references)
			//IL_0155: Unknown result type (might be due to invalid IL or missing references)
			//IL_015c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0163: Unknown result type (might be due to invalid IL or missing references)
			//IL_0168: Unknown result type (might be due to invalid IL or missing references)
			//IL_0184: Unknown result type (might be due to invalid IL or missing references)
			//IL_018b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0192: Unknown result type (might be due to invalid IL or missing references)
			//IL_0197: Unknown result type (might be due to invalid IL or missing references)
			//IL_0212: Unknown result type (might be due to invalid IL or missing references)
			//IL_0214: Unknown result type (might be due to invalid IL or missing references)
			//IL_0226: Unknown result type (might be due to invalid IL or missing references)
			//IL_0228: Unknown result type (might be due to invalid IL or missing references)
			if (getListContent == null)
			{
				throw new ArgumentNullException("getListContent");
			}
			if (onIndexChanged == null)
			{
				throw new ArgumentNullException("onIndexChanged");
			}
			if (listStyle == null)
			{
				listStyle = GUI.skin.button;
			}
			GUIContent val = selectedContent ?? GUIContent.none;
			Rect rect = GUILayoutUtility.GetRect(val, listStyle, (GUILayoutOption[])(object)new GUILayoutOption[1] { GUILayout.ExpandWidth(true) });
			bool changed = GUI.changed;
			bool flag = false;
			int controlID = GUIUtility.GetControlID((FocusType)2);
			Vector2 val2 = Vector2.zero;
			if ((int)Event.current.GetTypeForControl(controlID) == 1 && _visibleBox == this)
			{
				flag = true;
				val2 = Event.current.mousePosition;
			}
			if (GUI.Button(rect, val, listStyle))
			{
				_visibleBox = this;
				_cachedContents = getListContent();
			}
			if (_visibleBox == this)
			{
				GUI.enabled = false;
				GUI.color = new Color(1f, 1f, 1f, 2f);
				_dropdownLocation = GUIUtility.GUIToScreenPoint(new Vector2(((Rect)(ref rect)).x, ((Rect)(ref rect)).y + listStyle.CalcHeight(_cachedContents[0], 1f)));
				Vector2 val3 = default(Vector2);
				((Vector2)(ref val3))..ctor(((Rect)(ref rect)).width, listStyle.CalcHeight(_cachedContents[0], 1f) * (float)_cachedContents.Length);
				_innerRect = new Rect(0f, 0f, val3.x, val3.y);
				_outerRectScreen = new Rect(_dropdownLocation.x, _dropdownLocation.y, val3.x, val3.y);
				if (((Rect)(ref _outerRectScreen)).yMax > (float)windowYmax)
				{
					((Rect)(ref _outerRectScreen)).height = (float)windowYmax - ((Rect)(ref _outerRectScreen)).y;
					ref Rect outerRectScreen = ref _outerRectScreen;
					((Rect)(ref outerRectScreen)).width = ((Rect)(ref outerRectScreen)).width + 20f;
				}
				if (selectedContent == null)
				{
					_selectedItem = -1;
				}
				else
				{
					_selectedItem = Array.FindIndex(_cachedContents, (GUIContent c) => c.text == selectedContent.text && (Object)(object)c.image == (Object)(object)selectedContent.image);
				}
				_onIndexChanged = onIndexChanged;
				if (val2 != Vector2.zero && ((Rect)(ref _outerRectScreen)).Contains(GUIUtility.GUIToScreenPoint(val2)))
				{
					flag = false;
				}
			}
			if (flag)
			{
				_visibleBox = null;
			}
			GUI.changed = changed;
		}

		private void DrawDropdownList()
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			//IL_0014: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Unknown result type (might be due to invalid IL or missing references)
			//IL_003b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_004a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0051: Unknown result type (might be due to invalid IL or missing references)
			//IL_0056: Unknown result type (might be due to invalid IL or missing references)
			//IL_005c: Unknown result type (might be due to invalid IL or missing references)
			GUI.enabled = true;
			Vector2 val = GUIUtility.ScreenToGUIPoint(_dropdownLocation);
			Rect val2 = default(Rect);
			((Rect)(ref val2))..ctor(val.x, val.y, ((Rect)(ref _outerRectScreen)).width, ((Rect)(ref _outerRectScreen)).height);
			IMGUIUtils.DrawSolidBox(val2);
			_scrollPosition = GUI.BeginScrollView(val2, _scrollPosition, _innerRect, false, false);
			int num = GUI.SelectionGrid(_innerRect, _selectedItem, _cachedContents, 1);
			if (num != _selectedItem)
			{
				_onIndexChanged(num);
				_visibleBox = null;
			}
			GUI.EndScrollView(true);
		}

		/// <summary>
		/// Draws the dropdown list on top of all other window controls if it is open.
		/// This should always be called at the very end of area/window that `Show` was called in.
		/// Returns true if the dropdown list was opened and subsequently drawn.
		/// </summary>
		public bool DrawDropdownIfOpen()
		{
			if (_visibleBox == this)
			{
				_visibleBox.DrawDropdownList();
				return true;
			}
			return false;
		}
	}
	/// <summary>
	/// Base class for IMGUI windows that are implemented as full MonoBehaviours.
	/// Instantiate to add the window, only one instance should ever exist.
	/// Turn drawing the window on and off by setting the enable property (off by default).
	/// </summary>
	public abstract class ImguiWindow<T> : MonoBehaviour where T : ImguiWindow<T>
	{
		/// <summary>
		/// Instance of the window. Null if none were created yet.
		/// </summary>
		public static T Instance { get; private set; }

		/// <summary>
		/// Title of the window.
		/// </summary>
		public virtual string Title { get; set; }

		/// <summary>
		/// ID of the window, set to a random number by default.
		/// </summary>
		public int WindowId { get; set; }

		/// <summary>
		/// Position and size of the window.
		/// </summary>
		public virtual Rect WindowRect { get; set; }

		/// <summary>
		/// Minimum size of the window.
		/// </summary>
		public Vector2 MinimumSize { get; set; } = new Vector2(100f, 100f);

		/// <summary>
		/// Base constructor
		/// </summary>
		protected ImguiWindow()
		{
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			WindowId = ((Object)this).GetHashCode();
			Instance = (T)this;
			((Behaviour)this).enabled = false;
		}

		/// <summary>
		/// Make sure to call base.OnGUI when overriding!
		/// </summary>
		protected virtual void OnGUI()
		{
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_0039: Expected O, but got Unknown
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			//IL_003f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_004d: Unknown result type (might be due to invalid IL or missing references)
			//IL_007a: Unknown result type (might be due to invalid IL or missing references)
			//IL_007f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0088: Unknown result type (might be due to invalid IL or missing references)
			//IL_005a: Unknown result type (might be due to invalid IL or missing references)
			//IL_005f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0063: Unknown result type (might be due to invalid IL or missing references)
			//IL_0073: Unknown result type (might be due to invalid IL or missing references)
			//IL_0095: Unknown result type (might be due to invalid IL or missing references)
			//IL_009a: Unknown result type (might be due to invalid IL or missing references)
			//IL_009e: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
			GUISkin skin = GUI.skin;
			GUI.skin = IMGUIUtils.SolidBackgroundGuiSkin;
			WindowRect = GUILayout.Window(WindowId, WindowRect, new WindowFunction(DrawContentsInt), Title, Array.Empty<GUILayoutOption>());
			Rect windowRect = WindowRect;
			if (((Rect)(ref windowRect)).width < MinimumSize.x)
			{
				Rect windowRect2 = WindowRect;
				((Rect)(ref windowRect2)).width = MinimumSize.x;
				WindowRect = windowRect2;
			}
			windowRect = WindowRect;
			if (((Rect)(ref windowRect)).height < MinimumSize.y)
			{
				Rect windowRect3 = WindowRect;
				((Rect)(ref windowRect3)).height = MinimumSize.y;
				WindowRect = windowRect3;
			}
			GUI.skin = skin;
		}

		private void DrawContentsInt(int id)
		{
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0037: Unknown result type (might be due to invalid IL or missing references)
			//IL_0058: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
			int num = GUI.skin.window.border.top - 4;
			Rect windowRect = WindowRect;
			if (GUI.Button(new Rect(((Rect)(ref windowRect)).width - (float)num - 2f, 2f, (float)num, (float)num), "X"))
			{
				((Behaviour)this).enabled = false;
				return;
			}
			try
			{
				DrawContents();
				IMGUIUtils.DrawTooltip(WindowRect);
			}
			catch (Exception ex)
			{
				if (!ex.Message.Contains("GUILayout"))
				{
					KoikatuAPI.Logger.LogError((object)$"[{Title ?? ((object)this).GetType().FullName}] GUI crash: {ex}");
				}
			}
			WindowRect = IMGUIUtils.DragResizeEatWindow(id, WindowRect);
		}

		/// <summary>
		/// Should return the initial desired size of the window, adjusted to fit inside the screen space.
		/// </summary>
		protected abstract Rect GetDefaultWindowRect(Rect screenRect);

		/// <summary>
		/// Draw contents of the IMGUI window (this is inside of the GUILayout.Window func).
		/// Use GUILayout instead of GUI, and expect the window size to change during runtime.
		/// </summary>
		protected abstract void DrawContents();

		/// <summary>
		/// Make sure to call base.OnEnable when overriding!
		/// </summary>
		protected virtual void OnEnable()
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			if (WindowRect == default(Rect))
			{
				ResetWindowRect();
			}
		}

		/// <summary>
		/// Reset the window rect (position and size) to its default value.
		/// </summary>
		public void ResetWindowRect()
		{
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			Rect screenRect = default(Rect);
			((Rect)(ref screenRect))..ctor(0f, 0f, (float)Screen.width, (float)Screen.height);
			WindowRect = GetDefaultWindowRect(screenRect);
		}
	}
	/// <summary>
	/// API for adding Timeline support to other plugins. Support is done by registering interpolable models that appear in the interpolables list in Timeline.
	/// </summary>
	/// <remarks>
	/// Always call IsTimelineAvailable first and only call other methods in this class if it returns <c>true</c>.
	/// <example>
	/// Example usage (assuming using a KKAPI chara function controller):
	/// <code>
	/// if (TimelineCompatibility.IsTimelineAvailable())
	/// {
	///     TimelineCompatibility.AddCharaFunctionInterpolable&lt;int, PregnancyCharaController&gt;(
	///         GUID, "week", "Pregnancy week",
	///         (oci, parameter, leftValue, rightValue, factor) =&gt; parameter.Data.Week = Mathf.RoundToInt(Mathf.LerpUnclamped(leftValue, rightValue, factor)),
	///         null,
	///         (oci, parameter) =&gt; parameter.Data.Week);
	/// }
	/// </code>
	/// You can use other methods in this class if you are not working with function controllers.
	/// </example>
	/// This API probably won't work if called from a thread.
	/// </remarks>
	public static class TimelineCompatibility
	{
		/// <inheritdoc cref="T:KKAPI.Utilities.TimelineCompatibility.InterpolableDelegate`2" />
		public delegate void InterpolableCharaDelegate<in TValue, in TParameter>(OCIChar oci, TParameter parameter, TValue leftValue, TValue rightValue, float factor);

		/// <inheritdoc cref="T:KKAPI.Utilities.TimelineCompatibility.InterpolableDelegate`2" />
		public delegate void InterpolableDelegate(ObjectCtrlInfo oci, object parameter, object leftValue, object rightValue, float factor);

		/// <summary>
		/// Action that applies a value interpolated by Timeline.
		/// </summary>
		/// <remarks>
		/// <example>Example callback that changes a transform's position:<code>((Transform)parameter).localPosition = Vector3.LerpUnclamped((Vector3)leftValue, (Vector3)rightValue, factor);</code></example>
		/// If <typeparamref name="TValue" /> is a <c>bool</c> then simply use the <paramref name="leftValue" /> directly.
		/// </remarks>
		/// <typeparam name="TValue">The type of the value.</typeparam>
		/// <typeparam name="TParameter">The type of the parameter.</typeparam>
		/// <param name="oci">Target studio object.</param>
		/// <param name="parameter">Parameter that's being worked on.</param>
		/// <param name="leftValue">Value of the interpolable on the left side of current playback position.</param>
		/// <param name="rightValue">Value of the interpolable on the right side of current playback position.</param>
		/// <param name="factor">
		/// Point between <paramref name="leftValue" /> and <paramref name="rightValue" />we are currently at (percentage in 0-1 range).
		/// Use with <see cref="M:UnityEngine.Mathf.LerpUnclamped(System.Single,System.Single,System.Single)" /> and similar methods to get the final value. Make sure to use Unclamped lerp methods unless you need the percentage to be in the 0-1 range.
		/// </param>
		public delegate void InterpolableDelegate<in TValue, in TParameter>(ObjectCtrlInfo oci, TParameter parameter, TValue leftValue, TValue rightValue, float factor);

		private static class XmlConvertHelper
		{
			private static HashSet<Type> _supportedTypes = new HashSet<Type>
			{
				typeof(bool),
				typeof(byte),
				typeof(char),
				typeof(DateTime),
				typeof(DateTimeOffset),
				typeof(decimal),
				typeof(double),
				typeof(Guid),
				typeof(short),
				typeof(int),
				typeof(long),
				typeof(sbyte),
				typeof(float),
				typeof(TimeSpan),
				typeof(ushort),
				typeof(uint),
				typeof(ulong),
				typeof(string),
				typeof(Vector2),
				typeof(Vector3),
				typeof(Vector4),
				typeof(Quaternion),
				typeof(Color),
				typeof(Color32),
				typeof(Rect)
			};

			public static bool IsTypeSupported(Type t)
			{
				return _supportedTypes.Contains(t);
			}

			public static object Deserialize(string s, Type targetType)
			{
				//IL_024c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0293: Unknown result type (might be due to invalid IL or missing references)
				//IL_02e2: Unknown result type (might be due to invalid IL or missing references)
				//IL_0331: Unknown result type (might be due to invalid IL or missing references)
				//IL_0385: Unknown result type (might be due to invalid IL or missing references)
				//IL_03d9: Unknown result type (might be due to invalid IL or missing references)
				//IL_042d: Unknown result type (might be due to invalid IL or missing references)
				if (targetType == typeof(string))
				{
					return XmlConvert.DecodeName(s);
				}
				if (targetType == typeof(bool))
				{
					return XmlConvert.ToBoolean(s);
				}
				if (targetType == typeof(byte))
				{
					return XmlConvert.ToByte(s);
				}
				if (targetType == typeof(char))
				{
					return XmlConvert.ToChar(s);
				}
				if (targetType == typeof(DateTime))
				{
					return XmlConvert.ToDateTime(s, XmlDateTimeSerializationMode.Utc);
				}
				if (targetType == typeof(DateTimeOffset))
				{
					return XmlConvert.ToDateTimeOffset(s);
				}
				if (targetType == typeof(decimal))
				{
					return XmlConvert.ToDecimal(s);
				}
				if (targetType == typeof(double))
				{
					return XmlConvert.ToDouble(s);
				}
				if (targetType == typeof(Guid))
				{
					return XmlConvert.ToGuid(s);
				}
				if (targetType == typeof(short))
				{
					return XmlConvert.ToInt16(s);
				}
				if (targetType == typeof(int))
				{
					return XmlConvert.ToInt32(s);
				}
				if (targetType == typeof(long))
				{
					return XmlConvert.ToInt64(s);
				}
				if (targetType == typeof(sbyte))
				{
					return XmlConvert.ToSByte(s);
				}
				if (targetType == typeof(float))
				{
					return XmlConvert.ToSingle(s);
				}
				if (targetType == typeof(TimeSpan))
				{
					return XmlConvert.ToTimeSpan(s);
				}
				if (targetType == typeof(ushort))
				{
					return XmlConvert.ToUInt16(s);
				}
				if (targetType == typeof(uint))
				{
					return XmlConvert.ToUInt32(s);
				}
				if (targetType == typeof(ulong))
				{
					return XmlConvert.ToUInt64(s);
				}
				if (targetType == typeof(Vector2))
				{
					string[] array = s.Split(';');
					return (object)new Vector2(XmlConvert.ToSingle(array[0]), XmlConvert.ToSingle(array[1]));
				}
				if (targetType == typeof(Vector3))
				{
					string[] array2 = s.Split(';');
					return (object)new Vector3(XmlConvert.ToSingle(array2[0]), XmlConvert.ToSingle(array2[1]), XmlConvert.ToSingle(array2[2]));
				}
				if (targetType == typeof(Vector4))
				{
					string[] array3 = s.Split(';');
					return (object)new Vector4(XmlConvert.ToSingle(array3[0]), XmlConvert.ToSingle(array3[1]), XmlConvert.ToSingle(array3[2]), XmlConvert.ToSingle(array3[3]));
				}
				if (targetType == typeof(Quaternion))
				{
					string[] array4 = s.Split(';');
					return (object)new Quaternion(XmlConvert.ToSingle(array4[0]), XmlConvert.ToSingle(array4[1]), XmlConvert.ToSingle(array4[2]), XmlConvert.ToSingle(array4[3]));
				}
				if (targetType == typeof(Color))
				{
					string[] array5 = s.Split(';');
					return (object)new Color(XmlConvert.ToSingle(array5[0]), XmlConvert.ToSingle(array5[1]), XmlConvert.ToSingle(array5[2]), XmlConvert.ToSingle(array5[3]));
				}
				if (targetType == typeof(Color32))
				{
					string[] array6 = s.Split(';');
					return (object)new Color32(XmlConvert.ToByte(array6[0]), XmlConvert.ToByte(array6[1]), XmlConvert.ToByte(array6[2]), XmlConvert.ToByte(array6[3]));
				}
				if (targetType == typeof(Rect))
				{
					string[] array7 = s.Split(';');
					return (object)new Rect(XmlConvert.ToSingle(array7[0]), XmlConvert.ToSingle(array7[1]), XmlConvert.ToSingle(array7[2]), XmlConvert.ToSingle(array7[3]));
				}
				throw new NotSupportedException("Could not convert type " + targetType.FullName + " with XmlConvert, you have to convert it manually");
			}

			public static string Serialize(object o, Type targetType)
			{
				//IL_0230: Unknown result type (might be due to invalid IL or missing references)
				//IL_0235: Unknown result type (might be due to invalid IL or missing references)
				//IL_0236: Unknown result type (might be due to invalid IL or missing references)
				//IL_0246: Unknown result type (might be due to invalid IL or missing references)
				//IL_026a: Unknown result type (might be due to invalid IL or missing references)
				//IL_026f: Unknown result type (might be due to invalid IL or missing references)
				//IL_0278: Unknown result type (might be due to invalid IL or missing references)
				//IL_028e: Unknown result type (might be due to invalid IL or missing references)
				//IL_02a4: Unknown result type (might be due to invalid IL or missing references)
				//IL_02c9: Unknown result type (might be due to invalid IL or missing references)
				//IL_02ce: Unknown result type (might be due to invalid IL or missing references)
				//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
				//IL_02ed: Unknown result type (might be due to invalid IL or missing references)
				//IL_0303: Unknown result type (might be due to invalid IL or missing references)
				//IL_0319: Unknown result type (might be due to invalid IL or missing references)
				//IL_033e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0343: Unknown result type (might be due to invalid IL or missing references)
				//IL_034c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0362: Unknown result type (might be due to invalid IL or missing references)
				//IL_0378: Unknown result type (might be due to invalid IL or missing references)
				//IL_038e: Unknown result type (might be due to invalid IL or missing references)
				//IL_03b3: Unknown result type (might be due to invalid IL or missing references)
				//IL_03b8: Unknown result type (might be due to invalid IL or missing references)
				//IL_03c2: Unknown result type (might be due to invalid IL or missing references)
				//IL_03d9: Unknown result type (might be due to invalid IL or missing references)
				//IL_03f0: Unknown result type (might be due to invalid IL or missing references)
				//IL_0407: Unknown result type (might be due to invalid IL or missing references)
				//IL_042d: Unknown result type (might be due to invalid IL or missing references)
				//IL_0432: Unknown result type (might be due to invalid IL or missing references)
				//IL_043c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0453: Unknown result type (might be due to invalid IL or missing references)
				//IL_046a: Unknown result type (might be due to invalid IL or missing references)
				//IL_0481: Unknown result type (might be due to invalid IL or missing references)
				//IL_04a7: Unknown result type (might be due to invalid IL or missing references)
				//IL_04ac: Unknown result type (might be due to invalid IL or missing references)
				if (targetType == typeof(string))
				{
					return XmlConvert.EncodeName((string)o);
				}
				if (targetType == typeof(bool))
				{
					return XmlConvert.ToString((bool)o);
				}
				if (targetType == typeof(byte))
				{
					return XmlConvert.ToString((byte)o);
				}
				if (targetType == typeof(char))
				{
					return XmlConvert.ToString((char)o);
				}
				if (targetType == typeof(DateTime))
				{
					return XmlConvert.ToString((DateTime)o, XmlDateTimeSerializationMode.Utc);
				}
				if (targetType == typeof(DateTimeOffset))
				{
					return XmlConvert.ToString((DateTimeOffset)o);
				}
				if (targetType == typeof(decimal))
				{
					return XmlConvert.ToString((decimal)o);
				}
				if (targetType == typeof(double))
				{
					return XmlConvert.ToString((double)o);
				}
				if (targetType == typeof(Guid))
				{
					return XmlConvert.ToString((Guid)o);
				}
				if (targetType == typeof(short))
				{
					return XmlConvert.ToString((short)o);
				}
				if (targetType == typeof(int))
				{
					return XmlConvert.ToString((int)o);
				}
				if (targetType == typeof(long))
				{
					return XmlConvert.ToString((long)o);
				}
				if (targetType == typeof(sbyte))
				{
					return XmlConvert.ToString((sbyte)o);
				}
				if (targetType == typeof(float))
				{
					return XmlConvert.ToString((float)o);
				}
				if (targetType == typeof(TimeSpan))
				{
					return XmlConvert.ToString((TimeSpan)o);
				}
				if (targetType == typeof(ushort))
				{
					return XmlConvert.ToString((ushort)o);
				}
				if (targetType == typeof(uint))
				{
					return XmlConvert.ToString((uint)o);
				}
				if (targetType == typeof(ulong))
				{
					return XmlConvert.ToString((ulong)o);
				}
				if (targetType == typeof(Vector2))
				{
					Vector2 val = (Vector2)o;
					return XmlConvert.ToString(val.x) + ";" + XmlConvert.ToString(val.y);
				}
				if (targetType == typeof(Vector3))
				{
					Vector3 val2 = (Vector3)o;
					return XmlConvert.ToString(val2.x) + ";" + XmlConvert.ToString(val2.y) + ";" + XmlConvert.ToString(val2.z);
				}
				if (targetType == typeof(Vector4))
				{
					Vector4 val3 = (Vector4)o;
					return XmlConvert.ToString(val3.x) + ";" + XmlConvert.ToString(val3.y) + ";" + XmlConvert.ToString(val3.z) + ";" + XmlConvert.ToString(val3.w);
				}
				if (targetType == typeof(Quaternion))
				{
					Quaternion val4 = (Quaternion)o;
					return XmlConvert.ToString(val4.x) + ";" + XmlConvert.ToString(val4.y) + ";" + XmlConvert.ToString(val4.z) + ";" + XmlConvert.ToString(val4.w);
				}
				if (targetType == typeof(Color))
				{
					Color val5 = (Color)o;
					return XmlConvert.ToString(val5.r) + ";" + XmlConvert.ToString(val5.g) + ";" + XmlConvert.ToString(val5.b) + ";" + XmlConvert.ToString(val5.a);
				}
				if (targetType == typeof(Color32))
				{
					Color32 val6 = (Color32)o;
					return XmlConvert.ToString(val6.r) + ";" + XmlConvert.ToString(val6.g) + ";" + XmlConvert.ToString(val6.b) + ";" + XmlConvert.ToString(val6.a);
				}
				if (targetType == typeof(Rect))
				{
					Rect val7 = (Rect)o;
					return XmlConvert.ToString(((Rect)(ref val7)).x) + ";" + XmlConvert.ToString(((Rect)(ref val7)).y) + ";" + XmlConvert.ToString(((Rect)(ref val7)).width) + ";" + XmlConvert.ToString(((Rect)(ref val7)).height);
				}
				throw new NotSupportedException("Could not convert type " + targetType.FullName + " with XmlConvert, you have to convert it manually");
			}
		}

		private static Func<float> _getPlaybackTime;

		private static Func<float> _getDuration;

		private static Func<bool> _getIsPlaying;

		private static Action _play;

		private static MethodInfo _addInterpolableModelStatic;

		private static MethodInfo _addInterpolableModelDynamic;

		private static Action _refreshInterpolablesList;

		private static Type _interpolableDelegate;

		private static bool _initialized;

		private static readonly object _lockObj = new object();

		/// <summary>
		/// Check if Timeline is loaded and available to be used. If false, other methods in this class will throw.
		/// This must be called after all plugins finish loadeding (in Start/Main instead of constructors/Awake).
		/// It always returns false outside of studio.
		/// </summary>
		public static bool IsTimelineAvailable()
		{
			lock (_lockObj)
			{
				if (_initialized)
				{
					return _interpolableDelegate != null;
				}
				if (!(bool)AccessTools.Field(typeof(Chainloader), "_loaded").GetValue(null))
				{
					throw new InvalidOperationException("This API can't be used before all plugins finish loadeding (in constructors/Awake). Use it inside Start or Main instead.");
				}
				if (!StudioAPI.InsideStudio)
				{
					_initialized = true;
					return false;
				}
				try
				{
					Type type = Type.GetType("Timeline.Timeline,Timeline", throwOnError: false);
					if (type != null)
					{
						_getPlaybackTime = (Func<float>)Delegate.CreateDelegate(typeof(Func<float>), type.GetProperty("playbackTime", BindingFlags.Static | BindingFlags.Public).GetGetMethod());
						_getDuration = (Func<float>)Delegate.CreateDelegate(typeof(Func<float>), type.GetProperty("duration", BindingFlags.Static | BindingFlags.Public).GetGetMethod());
						_getIsPlaying = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), type.GetProperty("isPlaying", BindingFlags.Static | BindingFlags.Public).GetGetMethod());
						_play = (Action)Delegate.CreateDelegate(typeof(Action), type.GetMethod("Play", BindingFlags.Static | BindingFlags.Public));
						_addInterpolableModelStatic = type.GetMethod("AddInterpolableModelStatic", BindingFlags.Static | BindingFlags.Public);
						_addInterpolableModelDynamic = type.GetMethod("AddInterpolableModelDynamic", BindingFlags.Static | BindingFlags.Public);
						_refreshInterpolablesList = (Action)Delegate.CreateDelegate(typeof(Action), type.GetMethod("RefreshInterpolablesList", BindingFlags.Static | BindingFlags.Public));
						_interpolableDelegate = Type.GetType("Timeline.InterpolableDelegate,Timeline");
						_initialized = true;
						return true;
					}
				}
				catch (Exception ex)
				{
					Debug.LogError((object)("Exception caught when trying to find Timeline: " + ex));
				}
			}
			return false;
		}

		/// <summary>
		/// Gets current playback location in seconds.
		/// </summary>
		public static float GetPlaybackTime()
		{
			InitCheck();
			return _getPlaybackTime();
		}

		/// <summary>
		/// Gets the total duration in seconds.
		/// </summary>
		public static float GetDuration()
		{
			InitCheck();
			return _getDuration();
		}

		/// <summary>
		/// Check if timeline is currently playing.
		/// </summary>
		public static bool GetIsPlaying()
		{
			InitCheck();
			return _getIsPlaying();
		}

		/// <summary>
		/// Play/Pause timeline playback (toggles between the two).
		/// </summary>
		public static void Play()
		{
			InitCheck();
			_play();
		}

		/// <summary>
		/// Adds an interpolableModel with a dynamic parameter to the available interpolables list. This interpolable can then be instantiated by the user by adding a keyframe.
		/// The dynamic parameter means that every time user creates this interpolable, you can provide a different parameter - this allows having multiple instances of this interpolable for a single studio object. The instances are differentiated by the parameter, which must be unique and have a unique hash code (if the parameters have identical hashes they are treated as the same thing).
		/// Examples where this is useful: editing individual character bone positions/scales, changing color of individual accessories.
		/// If you want to make a global interpolable you can use AddInterpolableModelStatic instead.
		/// Try to keep the callbacks as light and self-contained as possible since they can be called on every frame during playback or UI usage (except the xml callbacks). If you need to find some object to later use in the callbacks, consider using it as the parameter (that way it will only be computed once and you can use it later for free, just make sure the parameter is always the same since if you have different parameters will create separate instances).
		/// </summary>
		/// <remarks>
		/// Use cases:
		/// <list type="bullet">
		/// <item>To make a global interpolable (affects overall studio state) set <paramref name="useOciInHash" /> to false and don't provide unique parameters (or any parameters at all).</item>
		/// <item>To make a single interpolable per studio object (e.g. changing a character's hair color) set <paramref name="useOciInHash" /> to true and don't provide unique parameters (or any parameters at all).</item>
		/// <item>To make multiple interpolables per studio object (e.g. changing color of different clothing items) set <paramref name="useOciInHash" /> to true and provide unique parameters that represent the exact thing that is being changed.
		/// How this works: When user adds a new interpolable then</item>
		/// </list>
		/// Execution order:
		/// <list type="number">
		/// <item>InterpolableModel is created and added</item>
		/// <item><paramref name="isCompatibleWithTarget" /> is called when any studio object is selected (null if nothing is selected)</item>
		/// <item>When user adds a new keyframe for this interpolable, <paramref name="isCompatibleWithTarget" /> is called to determine if it can be created.</item>
		/// <item><paramref name="getParameter" /> and <paramref name="getValue" /> are called in that order. The new interpolable's hash is computed based on <paramref name="useOciInHash" /> and the returned parameter.</item>
		/// <item><paramref name="shouldShow" /> and <paramref name="getFinalName" /> are called after creating the interpolable and every time the user does something that should update the UI.</item>
		/// <item>If playing, <paramref name="interpolateBefore" /> and <paramref name="interpolateAfter" /> are called in that order. <paramref name="checkIntegrity" /> called before each of them to determine if the callbacks should be ran. Put logic that affects the studio object here (e.g. changing bone position).</item>
		/// <item>When saving the studio scene or just the timeline data, <paramref name="writeParameterToXml" /> and <paramref name="writeValueToXml" /> are called as necessary.</item>
		/// </list>
		/// </remarks>
		/// <typeparam name="TValue">The type of the value.</typeparam>
		/// <typeparam name="TParameter">The type of the parameter.</typeparam>
		/// <param name="owner">Display name of the owner of this interpolable. It's used both in the UI and for serialization. Must not change between game restarts.</param>
		/// <param name="id">ID of this interpolable used for serialization. Must be unique and not change between game restarts.</param>
		/// <param name="name">Display name shown in the available interpolable list. It's also used for names of the created interpolable instances if <paramref name="getFinalName" /> is not provided.</param>
		/// <param name="interpolateBefore">
		/// Action to do around the start of the frame (inside Update).
		/// Make changes to the object state here (e.g. change transform position).
		/// <example><code>((Transform)parameter).localPosition = Vector3.LerpUnclamped((Vector3)leftValue, (Vector3)rightValue, factor);</code></example>
		/// </param>
		/// <param name="interpolateAfter">
		/// Action to do around the end of the frame (inside LateUpdate).
		/// Make changes to the object state here (e.g. change transform position) if you need to do them inside LateUpdate.
		/// <example><code>((Transform)parameter).localPosition = Vector3.LerpUnclamped((Vector3)leftValue, (Vector3)rightValue, factor);</code></example>
		/// </param>
		/// <param name="isCompatibleWithTarget">
		/// Func that should return true if this interpolable can be used on the given studio object.
		/// This is called before all other callbacks and before the interpolable is actually created.
		/// <example><code>oci is OCIChar</code></example>
		/// </param>
		/// <param name="getValue">
		/// Get the current value of this interpolable.
		/// If loading timeline data, <paramref name="readValueFromXml" /> is used instead.
		/// <example><code>((Transform)parameter).localPosition</code></example>
		/// </param>
		/// <param name="readValueFromXml">
		/// Deserialize a value of this interpolable from XML.
		/// It's optional as long as you use a common simple value type like <see cref="T:System.Single" /> or <see cref="T:UnityEngine.Vector3" /> that has a deserializer available.
		/// <example><code>node.ReadVector3("value")</code></example>
		/// </param>
		/// <param name="writeValueToXml">
		/// Serialize a value of this interpolable to XML.
		/// It's optional as long as you use a common simple value type like <see cref="T:System.Single" /> or <see cref="T:UnityEngine.Vector3" /> that has a serializer available.
		/// <example><code>writer.WriteValue("value", (Vector3)obj)</code></example>
		/// </param>
		/// <param name="getParameter">
		/// Get object/data to apply changes to.
		/// The main use of parameters is when you can have multiple instances of this interpolable on a single studio object - you can then use parameters to differentiate individual parts, e.g. bones.
		/// For example you can use the transform that this interporable will affect (set its position etc.) as a parameter - that way you can have separate interpolables for different transforms of the same studio object.
		/// This parameter will be passed to other callbacks, and it will be serialized and deserialized when saving/loading timeline data (serializing it is optional but without serializing the parameter you will lose it after scene reload).
		/// If you are using parameters, make sure to implement <paramref name="getFinalName" /> as well - it's used to give different names to interpolables based on the parameter (e.g. transform name).
		/// Note: Everything related to parameters is optional and can be skipped if you don't need multiple instances of the interpolable on a single studio object.
		/// Parameters should be hashable (hash should be stable during the game session).
		/// <example><code>((OCIChar)oci).GetChaControl().transform.Find("someBone")</code></example>
		/// </param>
		/// <param name="readParameterFromXml">
		/// Deserialize a parameter previosuly saved with <paramref name="writeParameterToXml" />.
		/// <example><code>return oci.guideObject.transformTarget.transform.Find(node.Attributes["parameter"].Value));</code></example>
		/// </param>
		/// <param name="writeParameterToXml">
		/// Serialize the parameter to store it inside timeline data.
		/// It will be later deserialized with <paramref name="readParameterFromXml" />.
		/// For example if you use a <see cref="T:UnityEngine.Transform" /> for your parameter, you can write its path or name if its unique, and then search for it when deserializing.
		/// <example><code>writer.WriteAttributeString("parameter", ((Transform)parameter).name);</code></example>
		/// </param>
		/// <param name="checkIntegrity">
		/// Check if the parameter and data are valid and can be interpolated.
		/// If false is returned, <paramref name="interpolateBefore" /> and <paramref name="interpolateAfter" /> are not called (everything else is unaffected).
		/// </param>
		/// <param name="useOciInHash">If true, assign this interpolable to a specific studio object. If false, the interpolable is global and most callbacks will be given <c>null</c> as the <see cref="T:Studio.ObjectCtrlInfo" /> argument.</param>
		/// <param name="getFinalName">Get a name for a newly created interpolable instance. Use to differentiate different instances of the same interpolable. If <c>null</c>, <paramref name="name" /> is used.</param>
		/// <param name="shouldShow">Check if this interpolable <b>instance</b> should apper in the list given the current state. This is called on every list refresh <b>after</b> the interpolable is created.</param>
		public static void AddInterpolableModelDynamic<TValue, TParameter>(string owner, string id, string name, InterpolableDelegate<TValue, TParameter> interpolateBefore, InterpolableDelegate<TValue, TParameter> interpolateAfter, Func<ObjectCtrlInfo, bool> isCompatibleWithTarget, Func<ObjectCtrlInfo, TParameter, TValue> getValue, Func<TParameter, XmlNode, TValue> readValueFromXml = null, Action<TParameter, XmlTextWriter, TValue> writeValueToXml = null, Func<ObjectCtrlInfo, TParameter> getParameter = null, Func<ObjectCtrlInfo, XmlNode, TParameter> readParameterFromXml = null, Action<ObjectCtrlInfo, XmlTextWriter, TParameter> writeParameterToXml = null, Func<ObjectCtrlInfo, TParameter, TValue, TValue, bool> checkIntegrity = null, bool useOciInHash = true, Func<string, ObjectCtrlInfo, TParameter, string> getFinalName = null, Func<ObjectCtrlInfo, TParameter, bool> shouldShow = null)
		{
			Type valueType = typeof(TValue);
			if (readValueFromXml == null)
			{
				if (!XmlConvertHelper.IsTypeSupported(valueType))
				{
					throw new ArgumentNullException("readValueFromXml", $"Can not convert type {valueType} automatically, you have to provide custom readValueFromXml");
				}
				readValueFromXml = (TParameter parameter, XmlNode node) => (TValue)XmlConvertHelper.Deserialize(node.Attributes["value"].Value, valueType);
			}
			if (writeValueToXml == null)
			{
				if (!XmlConvertHelper.IsTypeSupported(valueType))
				{
					throw new ArgumentNullException("writeValueToXml", $"Can not convert type {valueType} automatically, you have to provide custom writeValueToXml");
				}
				writeValueToXml = delegate(TParameter parameter, XmlTextWriter writer, TValue val)
				{
					writer.WriteAttributeString("value", XmlConvertHelper.Serialize(val, valueType));
				};
			}
			AddInterpolableModelDynamic(owner, id, name, (interpolateBefore != null) ? ((InterpolableDelegate)delegate(ObjectCtrlInfo oci, object parameter, object value, object rightValue, float factor)
			{
				interpolateBefore(oci, (TParameter)parameter, (TValue)value, (TValue)rightValue, factor);
			}) : null, (interpolateAfter != null) ? ((InterpolableDelegate)delegate(ObjectCtrlInfo oci, object parameter, object value, object rightValue, float factor)
			{
				interpolateAfter(oci, (TParameter)parameter, (TValue)value, (TValue)rightValue, factor);
			}) : null, isCompatibleWithTarget, (getValue != null) ? ((Func<ObjectCtrlInfo, object, object>)((ObjectCtrlInfo info, object param) => getValue(info, (TParameter)param))) : null, (object param, XmlNode node) => readValueFromXml((TParameter)param, node), delegate(object param, XmlTextWriter writer, object val)
			{
				writeValueToXml((TParameter)param, writer, (TValue)val);
			}, (getParameter != null) ? ((Func<ObjectCtrlInfo, object>)((ObjectCtrlInfo info) => getParameter(info))) : null, (readParameterFromXml != null) ? ((Func<ObjectCtrlInfo, XmlNode, object>)((ObjectCtrlInfo info, XmlNode node) => readParameterFromXml(info, node))) : null, (writeParameterToXml != null) ? ((Action<ObjectCtrlInfo, XmlTextWriter, object>)delegate(ObjectCtrlInfo info, XmlTextWriter writer, object param)
			{
				writeParameterToXml(info, writer, (TParameter)param);
			}) : null, (checkIntegrity != null) ? ((Func<ObjectCtrlInfo, object, object, object, bool>)((ObjectCtrlInfo info, object parameter, object left, object right) => checkIntegrity(info, (TParameter)parameter, (TValue)left, (TValue)right))) : null, useOciInHash, (getFinalName != null) ? ((Func<string, ObjectCtrlInfo, object, string>)((string s, ObjectCtrlInfo info, object param) => getFinalName(s, info, (TParameter)param))) : null, (shouldShow != null) ? ((Func<ObjectCtrlInfo, object, bool>)((ObjectCtrlInfo info, object parameter) => shouldShow(info, (TParameter)parameter))) : null);
		}

		/// <inheritdoc cref="M:KKAPI.Utilities.TimelineCompatibility.AddInterpolableModelDynamic``2(System.String,System.String,System.String,KKAPI.Utilities.TimelineCompatibility.InterpolableDelegate{``0,``1},KKAPI.Utilities.TimelineCompatibility.InterpolableDelegate{``0,``1},System.Func{Studio.ObjectCtrlInfo,System.Boolean},System.Func{Studio.ObjectCtrlInfo,``1,``0},System.Func{``1,System.Xml.XmlNode,``0},System.Action{``1,System.Xml.XmlTextWriter,``0},System.Func{Studio.ObjectCtrlInfo,``1},System.Func{Studio.ObjectCtrlInfo,System.Xml.XmlNode,``1},System.Action{Studio.ObjectCtrlInfo,System.Xml.XmlTextWriter,``1},System.Func{Studio.ObjectCtrlInfo,``1,``0,``0,System.Boolean},System.Boolean,System.Func{System.String,Studio.ObjectCtrlInfo,``1,System.String},System.Func{Studio.ObjectCtrlInfo,``1,System.Boolean})" />
		public static void AddInterpolableModelDynamic(string owner, string id, string name, InterpolableDelegate interpolateBefore, InterpolableDelegate interpolateAfter, Func<ObjectCtrlInfo, bool> isCompatibleWithTarget, Func<ObjectCtrlInfo, object, object> getValue, Func<object, XmlNode, object> readValueFromXml, Action<object, XmlTextWriter, object> writeValueToXml, Func<ObjectCtrlInfo, object> getParameter, Func<ObjectCtrlInfo, XmlNode, object> readParameterFromXml = null, Action<ObjectCtrlInfo, XmlTextWriter, object> writeParameterToXml = null, Func<ObjectCtrlInfo, object, object, object, bool> checkIntegrity = null, bool useOciInHash = true, Func<string, ObjectCtrlInfo, object, string> getFinalName = null, Func<ObjectCtrlInfo, object, bool> shouldShow = null)
		{
			InitCheck();
			if (owner == null)
			{
				throw new ArgumentNullException("owner");
			}
			if (id == null)
			{
				throw new ArgumentNullException("id");
			}
			if (name == null)
			{
				throw new ArgumentNullException("name");
			}
			if (isCompatibleWithTarget == null)
			{
				throw new ArgumentNullException("isCompatibleWithTarget");
			}
			if (getValue == null)
			{
				throw new ArgumentNullException("getValue");
			}
			if (readValueFromXml == null)
			{
				throw new ArgumentNullException("readValueFromXml");
			}
			if (writeValueToXml == null)
			{
				throw new ArgumentNullException("writeValueToXml");
			}
			Delegate obj = null;
			if (interpolateBefore != null)
			{
				obj = Delegate.CreateDelegate(_interpolableDelegate, interpolateBefore.Target, interpolateBefore.Method);
			}
			Delegate obj2 = null;
			if (interpolateAfter != null)
			{
				obj2 = Delegate.CreateDelegate(_interpolableDelegate, interpolateAfter.Target, interpolateAfter.Method);
			}
			_addInterpolableModelDynamic.Invoke(null, new object[16]
			{
				owner, id, name, obj, obj2, isCompatibleWithTarget, getValue, readValueFromXml, writeValueToXml, getParameter,
				readParameterFromXml, writeParameterToXml, checkIntegrity, useOciInHash, getFinalName, shouldShow
			});
		}

		/// <summary>
		/// Adds an interpolableModel to the available interpolables list. This interpolable can then be instantiated by the user by adding a keyframe.
		/// User can create a single instance of this interpolable for each studio object (or single instance globally if <paramref name="useOciInHash" /> is <c>false</c>). If you want to have multiple instances of this interpolable for a single studio object use AddInterpolableModelDynamic instead.
		/// Try to keep the callbacks as light and self-contained as possible since they can be called on every frame during playback or UI usage (except the xml callbacks).
		/// </summary>
		/// <param name="parameter">Optional parameter for this interpolable. Mostly useful for global interpolables where required objects might be expensive to get.</param>
		/// <inheritdoc cref="M:KKAPI.Utilities.TimelineCompatibility.AddInterpolableModelDynamic``2(System.String,System.String,System.String,KKAPI.Utilities.TimelineCompatibility.InterpolableDelegate{``0,``1},KKAPI.Utilities.TimelineCompatibility.InterpolableDelegate{``0,``1},System.Func{Studio.ObjectCtrlInfo,System.Boolean},System.Func{Studio.ObjectCtrlInfo,``1,``0},System.Func{``1,System.Xml.XmlNode,``0},System.Action{``1,System.Xml.XmlTextWriter,``0},System.Func{Studio.ObjectCtrlInfo,``1},System.Func{Studio.ObjectCtrlInfo,System.Xml.XmlNode,``1},System.Action{Studio.ObjectCtrlInfo,System.Xml.XmlTextWriter,``1},System.Func{Studio.ObjectCtrlInfo,``1,``0,``0,System.Boolean},System.Boolean,System.Func{System.String,Studio.ObjectCtrlInfo,``1,System.String},System.Func{Studio.ObjectCtrlInfo,``1,System.Boolean})" />
		public static void AddInterpolableModelStatic<TValue, TParameter>(string owner, string id, TParameter parameter, string name, InterpolableDelegate<TValue, TParameter> interpolateBefore, InterpolableDelegate<TValue, TParameter> interpolateAfter, Func<ObjectCtrlInfo, bool> isCompatibleWithTarget, Func<ObjectCtrlInfo, TParameter, TValue> getValue, Func<TParameter, XmlNode, TValue> readValueFromXml = null, Action<TParameter, XmlTextWriter, TValue> writeValueToXml = null, Func<ObjectCtrlInfo, XmlNode, TParameter> readParameterFromXml = null, Action<ObjectCtrlInfo, XmlTextWriter, TParameter> writeParameterToXml = null, Func<ObjectCtrlInfo, TParameter, TValue, TValue, bool> checkIntegrity = null, bool useOciInHash = true, Func<string, ObjectCtrlInfo, TParameter, string> getFinalName = null, Func<ObjectCtrlInfo, TParameter, bool> shouldShow = null)
		{
			Type valueType = typeof(TValue);
			if (readValueFromXml == null)
			{
				if (!XmlConvertHelper.IsTypeSupported(valueType))
				{
					throw new ArgumentNullException("readValueFromXml", $"Can not convert type {valueType} automatically, you have to provide custom readValueFromXml");
				}
				readValueFromXml = (TParameter param, XmlNode node) => (TValue)XmlConvertHelper.Deserialize(node.Attributes["value"].Value, valueType);
			}
			if (writeValueToXml == null)
			{
				if (!XmlConvertHelper.IsTypeSupported(valueType))
				{
					throw new ArgumentNullException("writeValueToXml", $"Can not convert type {valueType} automatically, you have to provide custom writeValueToXml");
				}
				writeValueToXml = delegate(TParameter param, XmlTextWriter writer, TValue val)
				{
					writer.WriteAttributeString("value", XmlConvertHelper.Serialize(val, valueType));
				};
			}
			AddInterpolableModelStatic(owner, id, parameter, name, (interpolateBefore != null) ? ((InterpolableDelegate)delegate(ObjectCtrlInfo oci, object param, object value, object rightValue, float factor)
			{
				interpolateBefore(oci, (TParameter)param, (TValue)value, (TValue)rightValue, factor);
			}) : null, (interpolateAfter != null) ? ((InterpolableDelegate)delegate(ObjectCtrlInfo oci, object param, object value, object rightValue, float factor)
			{
				interpolateAfter(oci, (TParameter)param, (TValue)value, (TValue)rightValue, factor);
			}) : null, isCompatibleWithTarget, (getValue != null) ? ((Func<ObjectCtrlInfo, object, object>)((ObjectCtrlInfo info, object param) => getValue(info, (TParameter)param))) : null, (object param, XmlNode node) => readValueFromXml((TParameter)param, node), delegate(object param, XmlTextWriter writer, object val)
			{
				writeValueToXml((TParameter)param, writer, (TValue)val);
			}, (readParameterFromXml != null) ? ((Func<ObjectCtrlInfo, XmlNode, object>)((ObjectCtrlInfo info, XmlNode node) => readParameterFromXml(info, node))) : null, (writeParameterToXml != null) ? ((Action<ObjectCtrlInfo, XmlTextWriter, object>)delegate(ObjectCtrlInfo info, XmlTextWriter writer, object param)
			{
				writeParameterToXml(info, writer, (TParameter)param);
			}) : null, (checkIntegrity != null) ? ((Func<ObjectCtrlInfo, object, object, object, bool>)((ObjectCtrlInfo info, object param, object left, object right) => checkIntegrity(info, (TParameter)param, (TValue)left, (TValue)right))) : null, useOciInHash, (getFinalName != null) ? ((Func<string, ObjectCtrlInfo, object, string>)((string s, ObjectCtrlInfo info, object param) => getFinalName(s, info, (TParameter)param))) : null, (shouldShow != null) ? ((Func<ObjectCtrlInfo, object, bool>)((ObjectCtrlInfo info, object param) => shouldShow(info, (TParameter)param))) : null);
		}

		/// <inheritdoc cref="M:KKAPI.Utilities.TimelineCompatibility.AddInterpolableModelStatic``2(System.String,System.String,``1,System.String,KKAPI.Utilities.TimelineCompatibility.InterpolableDelegate{``0,``1},KKAPI.Utilities.TimelineCompatibility.InterpolableDelegate{``0,``1},System.Func{Studio.ObjectCtrlInfo,System.Boolean},System.Func{Studio.ObjectCtrlInfo,``1,``0},System.Func{``1,System.Xml.XmlNode,``0},System.Action{``1,System.Xml.XmlTextWriter,``0},System.Func{Studio.ObjectCtrlInfo,System.Xml.XmlNode,``1},System.Action{Studio.ObjectCtrlInfo,System.Xml.XmlTextWriter,``1},System.Func{Studio.ObjectCtrlInfo,``1,``0,``0,System.Boolean},System.Boolean,System.Func{System.String,Studio.ObjectCtrlInfo,``1,System.String},System.Func{Studio.ObjectCtrlInfo,``1,System.Boolean})" />
		public static void AddInterpolableModelStatic(string owner, string id, object parameter, string name, InterpolableDelegate interpolateBefore, InterpolableDelegate interpolateAfter, Func<ObjectCtrlInfo, bool> isCompatibleWithTarget, Func<ObjectCtrlInfo, object, object> getValue, Func<object, XmlNode, object> readValueFromXml, Action<object, XmlTextWriter, object> writeValueToXml, Func<ObjectCtrlInfo, XmlNode, object> readParameterFromXml = null, Action<ObjectCtrlInfo, XmlTextWriter, object> writeParameterToXml = null, Func<ObjectCtrlInfo, object, object, object, bool> checkIntegrity = null, bool useOciInHash = true, Func<string, ObjectCtrlInfo, object, string> getFinalName = null, Func<ObjectCtrlInfo, object, bool> shouldShow = null)
		{
			InitCheck();
			if (owner == null)
			{
				throw new ArgumentNullException("owner");
			}
			if (id == null)
			{
				throw new ArgumentNullException("id");
			}
			if (name == null)
			{
				throw new ArgumentNullException("name");
			}
			if (isCompatibleWithTarget == null)
			{
				throw new ArgumentNullException("isCompatibleWithTarget");
			}
			if (getValue == null)
			{
				throw new ArgumentNullException("getValue");
			}
			if (readValueFromXml == null)
			{
				throw new ArgumentNullException("readValueFromXml");
			}
			if (writeValueToXml == null)
			{
				throw new ArgumentNullException("writeValueToXml");
			}
			Delegate obj = null;
			if (interpolateBefore != null)
			{
				obj = Delegate.CreateDelegate(_interpolableDelegate, interpolateBefore.Target, interpolateBefore.Method);
			}
			Delegate obj2 = null;
			if (interpolateAfter != null)
			{
				obj2 = Delegate.CreateDelegate(_interpolableDelegate, interpolateAfter.Target, interpolateAfter.Method);
			}
			_addInterpolableModelStatic.Invoke(null, new object[16]
			{
				owner, id, parameter, name, obj, obj2, isCompatibleWithTarget, getValue, readValueFromXml, writeValueToXml,
				readParameterFromXml, writeParameterToXml, checkIntegrity, useOciInHash, getFinalName, shouldShow
			});
		}

		/// <summary>
		/// Adds an interpolableModel that targets CharaCustomFunctionControllers on characters to the available interpolables list. This interpolable can then be instantiated by the user by adding a keyframe.
		/// </summary>
		/// <typeparam name="TValue">The type of the value.</typeparam>
		/// <typeparam name="TController">Type of a plugin's <see cref="T:KKAPI.Chara.CharaCustomFunctionController" />.</typeparam>
		/// <inheritdoc cref="M:KKAPI.Utilities.TimelineCompatibility.AddInterpolableModelDynamic``2(System.String,System.String,System.String,KKAPI.Utilities.TimelineCompatibility.InterpolableDelegate{``0,``1},KKAPI.Utilities.TimelineCompatibility.InterpolableDelegate{``0,``1},System.Func{Studio.ObjectCtrlInfo,System.Boolean},System.Func{Studio.ObjectCtrlInfo,``1,``0},System.Func{``1,System.Xml.XmlNode,``0},System.Action{``1,System.Xml.XmlTextWriter,``0},System.Func{Studio.ObjectCtrlInfo,``1},System.Func{Studio.ObjectCtrlInfo,System.Xml.XmlNode,``1},System.Action{Studio.ObjectCtrlInfo,System.Xml.XmlTextWriter,``1},System.Func{Studio.ObjectCtrlInfo,``1,``0,``0,System.Boolean},System.Boolean,System.Func{System.String,Studio.ObjectCtrlInfo,``1,System.String},System.Func{Studio.ObjectCtrlInfo,``1,System.Boolean})" />
		public static void AddCharaFunctionInterpolable<TValue, TController>(string owner, string id, string name, InterpolableCharaDelegate<TValue, TController> interpolateBefore, InterpolableCharaDelegate<TValue, TController> interpolateAfter, Func<OCIChar, TController, TValue> getValue, Func<TController, XmlNode, TValue> readValueFromXml = null, Action<TController, XmlTextWriter, TValue> writeValueToXml = null, Func<OCIChar, TController, TValue, TValue, bool> checkIntegrity = null, bool useOciInHash = true, Func<string, OCIChar, TController, string> getFinalName = null, Func<OCIChar, TController, bool> shouldShow = null) where TController : CharaCustomFunctionController
		{
			if (getValue == null)
			{
				throw new ArgumentNullException("getValue");
			}
			AddInterpolableModelDynamic(owner, id, name, (interpolateBefore != null) ? ((InterpolableDelegate<TValue, TController>)delegate(ObjectCtrlInfo oci, TController parameter, TValue value, TValue rightValue, float factor)
			{
				//IL_0007: Unknown result type (might be due to invalid IL or missing references)
				//IL_0017: Expected O, but got Unknown
				interpolateBefore((OCIChar)oci, parameter, value, rightValue, factor);
			}) : null, (interpolateAfter != null) ? ((InterpolableDelegate<TValue, TController>)delegate(ObjectCtrlInfo oci, TController parameter, TValue value, TValue rightValue, float factor)
			{
				//IL_0007: Unknown result type (might be due to invalid IL or missing references)
				//IL_0017: Expected O, but got Unknown
				interpolateAfter((OCIChar)oci, parameter, value, rightValue, factor);
			}) : null, (ObjectCtrlInfo oci) => oci is OCIChar, (ObjectCtrlInfo oci, TController parameter) => getValue((OCIChar)oci, parameter), readValueFromXml, writeValueToXml, (ObjectCtrlInfo oci) => ((Component)StudioObjectExtensions.GetChaControl((OCIChar)oci)).GetComponent<TController>(), null, null, (checkIntegrity != null) ? ((Func<ObjectCtrlInfo, TController, TValue, TValue, bool>)((ObjectCtrlInfo info, TController controller, TValue leftValue, TValue rightValue) => checkIntegrity((OCIChar)info, controller, leftValue, rightValue))) : null, useOciInHash, (getFinalName != null) ? ((Func<string, ObjectCtrlInfo, TController, string>)((string s, ObjectCtrlInfo info, TController param) => getFinalName(s, (OCIChar)info, param))) : null, (shouldShow != null) ? ((Func<ObjectCtrlInfo, TController, bool>)((ObjectCtrlInfo info, TController controller) => shouldShow((OCIChar)info, controller))) : null);
		}

		/// <summary>
		/// Refreshes the list of displayed interpolables. This function is quite heavy as it must go through each InterpolableModel and check if it's compatible with the current target.
		/// It is called automatically by Timeline when selecting another Workspace object or GuideObject.
		/// This triggers visibility checks of all interpolables and can be used to force update all instances of your interpolables if something important changes and Timeline doesn't notice it.
		/// </summary>
		public static void RefreshInterpolablesList()
		{
			InitCheck();
			if (_refreshInterpolablesList != null)
			{
				_refreshInterpolablesList();
			}
		}

		private static void InitCheck()
		{
			if (!_initialized)
			{
				throw new InvalidOperationException("TimelineCompatibility was not initialized. Use IsTimelineAvailable() first");
			}
			if (_interpolableDelegate == null)
			{
				if (StudioAPI.InsideStudio)
				{
					throw new InvalidOperationException("Timeline is not installed or an incompatible version is installed. Use IsTimelineAvailable() to check if it's available before using this API");
				}
				throw new InvalidOperationException("Timeline is only available inside studio. Use IsTimelineAvailable() to check if it's available before using this API");
			}
		}
	}
	/// <summary>
	/// Class that specifies how a setting should be displayed inside the ConfigurationManager settings window.
	///
	/// Usage:
	/// You can use this copy of the class instead of including it in your own plugin.
	/// Make a new instance, assign any fields that you want to override, and pass it as a tag for your setting.
	///
	/// If a field is null (default), it will be ignored and won't change how the setting is displayed.
	/// If a field is non-null (you assigned a value to it), it will override default behavior.
	/// </summary>
	///
	/// <example> 
	/// Here's an example of overriding order of settings and marking one of the settings as advanced:
	/// <code>
	/// // Override IsAdvanced and Order
	/// Config.Bind("X", "1", 1, new ConfigDescription("", null, new ConfigurationManagerAttributes { IsAdvanced = true, Order = 3 }));
	/// // Override only Order, IsAdvanced stays as the default value assigned by ConfigManager
	/// Config.Bind("X", "2", 2, new ConfigDescription("", null, new ConfigurationManagerAttributes { Order = 1 }));
	/// Config.Bind("X", "3", 3, new ConfigDescription("", null, new ConfigurationManagerAttributes { Order = 2 }));
	/// </code>
	/// </example>
	///
	/// <remarks> 
	/// You can read more and see examples in the readme at https://github.com/BepInEx/BepInEx.ConfigurationManager
	/// You can optionally remove fields that you won't use from this class, it's the same as leaving them null.
	/// </remarks>
	public sealed class ConfigurationManagerAttributes
	{
		/// <summary>
		/// Custom setting draw action that allows polling keyboard input with the Input class.
		/// Note: Make sure to focus on your UI control when you are accepting input so user doesn't type in the search box or in another setting (best to do this on every frame).
		/// If you don't draw any selectable UI controls You can use `GUIUtility.keyboardControl = -1;` on every frame to make sure that nothing is selected.
		/// </summary>
		/// <example>
		/// CustomHotkeyDrawer = (ConfigEntryBase setting, ref bool isEditing) =&gt;
		/// {
		///     if (isEditing)
		///     {
		///         // Make sure nothing else is selected since we aren't focusing on a text box with GUI.FocusControl.
		///         GUIUtility.keyboardControl = -1;
		///
		///         // Use Input.GetKeyDown and others here, remember to set isEditing to false after you're done!
		///         // It's best to check Input.anyKeyDown and set isEditing to false immediately if it's true,
		///         // so that the input doesn't have a chance to propagate to the game itself.
		///
		///         if (GUILayout.Button("Stop"))
		///             isEditing = false;
		///     }
		///     else
		///     {
		///         if (GUILayout.Button("Start"))
		///             isEditing = true;
		///     }
		///
		///     // This will only be true when isEditing is true and you hold any key
		///     GUILayout.Label("Any key pressed: " + Input.anyKey);
		/// }
		/// </example>
		/// <param name="setting">
		/// Setting currently being set (if available).
		/// </param>
		/// <param name="isCurrentlyAcceptingInput">
		/// Set this ref parameter to true when you want the current setting drawer to receive Input events.
		/// The value will persist after being set, use it to see if the current instance is being edited.
		/// Remember to set it to false after you are done!
		/// </param>
		public delegate void CustomHotkeyDrawerFunc(ConfigEntryBase setting, ref bool isCurrentlyAcceptingInput);

		/// <summary>
		/// Should the setting be shown as a percentage (only use with value range settings).
		/// </summary>
		public bool? ShowRangeAsPercent;

		/// <summary>
		/// Custom setting editor (OnGUI code that replaces the default editor provided by ConfigurationManager).
		/// See below for a deeper explanation. Using a custom drawer will cause many of the other fields to do nothing.
		/// </summary>
		public Action<ConfigEntryBase> CustomDrawer;

		/// <summary>
		/// Custom setting editor that allows polling keyboard input with the Input (or UnityInput) class.
		/// Use either CustomDrawer or CustomHotkeyDrawer, using both at the same time leads to undefined behaviour.
		/// </summary>
		public CustomHotkeyDrawerFunc CustomHotkeyDrawer;

		/// <summary>
		/// Show this setting in the settings screen at all? If false, don't show.
		/// </summary>
		public bool? Browsable;

		/// <summary>
		/// Category the setting is under. Null to be directly under the plugin.
		/// </summary>
		public string Category;

		/// <summary>
		/// If set, a "Default" button will be shown next to the setting to allow resetting to default.
		/// </summary>
		public object DefaultValue;

		/// <summary>
		/// Force the "Reset" button to not be displayed, even if a valid DefaultValue is available. 
		/// </summary>
		public bool? HideDefaultButton;

		/// <summary>
		/// Force the setting name to not be displayed. Should only be used with a <see cref="F:KKAPI.Utilities.ConfigurationManagerAttributes.CustomDrawer" /> to get more space.
		/// Can be used together with <see cref="F:KKAPI.Utilities.ConfigurationManagerAttributes.HideDefaultButton" /> to gain even more space.
		/// </summary>
		public bool? HideSettingName;

		/// <summary>
		/// Optional description shown when hovering over the setting.
		/// Not recommended, provide the description when creating the setting instead.
		/// </summary>
		public string Description;

		/// <summary>
		/// Name of the setting.
		/// </summary>
		public string DispName;

		/// <summary>
		/// Order of the setting on the settings list relative to other settings in a category.
		/// 0 by default, higher number is higher on the list.
		/// </summary>
		public int? Order;

		/// <summary>
		/// Only show the value, don't allow editing it.
		/// </summary>
		public bool? ReadOnly;

		/// <summary>
		/// If true, don't show the setting by default. User has to turn on showing advanced settings or search for it.
		/// </summary>
		public bool? IsAdvanced;

		/// <summary>
		/// Custom converter from setting type to string for the built-in editor textboxes.
		/// </summary>
		public Func<object, string> ObjToStr;

		/// <summary>
		/// Custom converter from string to setting type for the built-in editor textboxes.
		/// </summary>
		public Func<string, object> StrToObj;
	}
	/// <summary>
	/// Utility methods for working with coroutines.
	/// </summary>
	public static class CoroutineUtils
	{
		/// <summary>
		/// Cached WaitForEndOfFrame. Use instead of creating a new instance every time to reduce garbage production.
		/// </summary>
		public static readonly WaitForEndOfFrame WaitForEndOfFrame = new WaitForEndOfFrame();

		/// <summary>
		/// Create a coroutine that calls the appendCoroutine after baseCoroutine finishes
		/// </summary>
		public static IEnumerator AppendCo(this IEnumerator baseCoroutine, IEnumerator appendCoroutine)
		{
			return ComposeCoroutine(baseCoroutine, appendCoroutine);
		}

		/// <summary>
		/// Create a coroutine that calls the yieldInstruction after baseCoroutine finishes.
		/// Useless on its own, append further coroutines to run after this.
		/// </summary>
		public static IEnumerator AppendCo(this IEnumerator baseCoroutine, YieldInstruction yieldInstruction)
		{
			return new object[2] { baseCoroutine, yieldInstruction }.GetEnumerator();
		}

		/// <summary>
		/// Create a coroutine that calls each of the actions in order after base coroutine finishes.
		/// One action is called per frame. First action is called right after the coroutine finishes.
		/// </summary>
		public static IEnumerator AppendCo(this IEnumerator baseCoroutine, params Action[] actions)
		{
			return ComposeCoroutine(baseCoroutine, CreateCoroutine(actions));
		}

		/// <summary>
		/// Create a coroutine that calls each of the action delegates on consecutive frames.
		/// One action is called per frame. First action is called right away. There is no frame skip after the last action.
		/// </summary>
		public static IEnumerator CreateCoroutine(params Action[] actions)
		{
			if (actions == null)
			{
				throw new ArgumentNullException("actions");
			}
			bool first = true;
			foreach (Action action in actions)
			{
				if (first)
				{
					first = false;
				}
				else
				{
					yield return null;
				}
				action();
			}
		}

		/// <summary>
		/// Create a coroutine that calls each of the action delegates on consecutive frames.
		/// One action is called per frame. First action is called right after the yieldInstruction. There is no frame skip after the last action.
		/// </summary>
		public static IEnumerator CreateCoroutine(YieldInstruction yieldInstruction, params Action[] actions)
		{
			if (yieldInstruction == null)
			{
				throw new ArgumentNullException("yieldInstruction");
			}
			if (actions == null)
			{
				throw new ArgumentNullException("actions");
			}
			yield return yieldInstruction;
			yield return CreateCoroutine(actions);
		}

		/// <summary>
		/// Create a coroutine that calls each of the supplied coroutines in order.
		/// </summary>
		public static IEnumerator ComposeCoroutine(params IEnumerator[] coroutine)
		{
			return coroutine.GetEnumerator();
		}

		/// <summary>
		/// Create a coroutine that is the same as the supplied coroutine, except every time it yields the onYieldAction is invoked.
		/// (i.e. onYieldAction is invoked after every yield return in the original coroutine)
		/// If the coroutine returns another coroutine, the action is not called for yields performed by the returned coroutine, only the topmost one. Use FlattenCo if that's an issue.
		/// </summary>
		public static IEnumerator AttachToYield(this IEnumerator coroutine, Action onYieldAction)
		{
			if (coroutine == null)
			{
				throw new ArgumentNullException("coroutine");
			}
			if (onYieldAction == null)
			{
				throw new ArgumentNullException("onYieldAction");
			}
			while (coroutine.MoveNext())
			{
				onYieldAction();
				yield return coroutine.Current;
			}
		}

		/// <summary>
		/// Flatten the coroutine to yield all values directly. Any coroutines yield returned by this coroutine will have their values directly returned by this new coroutine (this is recursive).
		/// For example if another coroutine is yielded by this coroutine, the yielded coroutine will not be returned and instead the values that it yields will be returned.
		/// If a yielded coroutine yields yet another coroutine, that second coroutine's values will be returned directly from the flattened coroutine.
		/// </summary>
		public static IEnumerator FlattenCo(this IEnumerator coroutine)
		{
			if (coroutine == null)
			{
				throw new ArgumentNullException("coroutine");
			}
			while (coroutine.MoveNext())
			{
				object current = coroutine.Current;
				if (current is IEnumerator coroutine2)
				{
					IEnumerator flattenedSubCo = coroutine2.FlattenCo();
					while (flattenedSubCo.MoveNext())
					{
						yield return flattenedSubCo.Current;
					}
				}
				else
				{
					yield return current;
				}
			}
		}

		/// <summary>
		/// Remove yields from the coroutine, making its code run immediately.
		/// </summary>
		/// <param name="coroutine">Coroutine to strip</param>
		/// <param name="onlyStripNulls">Should only yield return null be stripped? If false, all yields are stripped</param>
		/// <param name="flatten">
		/// Should the coroutine be flattened before stripping it? 
		/// If this is false then yields from coroutines returned by this coroutine will not be stripped. 
		/// If this and onlyStripNulls are both false, coroutines returned by this coroutine will not be executed.
		/// </param>
		public static IEnumerator StripYields(this IEnumerator coroutine, bool onlyStripNulls = true, bool flatten = true)
		{
			if (coroutine == null)
			{
				throw new ArgumentNullException("coroutine");
			}
			if (flatten)
			{
				coroutine = coroutine.FlattenCo();
			}
			while (coroutine.MoveNext())
			{
				if (onlyStripNulls)
				{
					object current = coroutine.Current;
					if (current != null)
					{
						yield return current;
					}
				}
			}
		}

		/// <summary>
		/// Fully executes the coroutine synchronously (immediately run all of its code till completion).
		/// </summary>
		public static void RunImmediately(this IEnumerator coroutine)
		{
			coroutine = coroutine.FlattenCo();
			while (coroutine.MoveNext())
			{
			}
		}

		/// <summary>
		/// Prevent a coroutine from getting stopped by exceptions. Exceptions are caught and logged.
		/// Code after the exception is thrown doesn't run up until the next yield. The coroutine continues after the yield then.
		/// </summary>
		public static IEnumerator PreventFromCrashing(this IEnumerator coroutine)
		{
			if (coroutine == null)
			{
				throw new ArgumentNullException("coroutine");
			}
			while (true)
			{
				try
				{
					if (!coroutine.MoveNext())
					{
						break;
					}
				}
				catch (Exception ex)
				{
					Debug.LogException(ex);
					break;
				}
				yield return coroutine.Current;
			}
		}

		/// <summary>
		/// Find the compiler-generated MoveNext method that contains the Coroutine/UniTask code. It can be used to apply transpliers to Coroutines and UniTasks.
		/// Note: When writing transpliers for coroutines you might want to turn off the "Decompiler\Decompile enumerators" setting in DnSpy so that you can see the real code.
		/// UniTasks are considered "async/await" so you need to turn off the "Decompile async methods" setting instead.
		/// </summary>
		public static MethodInfo GetMoveNext(MethodBase targetMethod)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Expected O, but got Unknown
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Expected O, but got Unknown
			ILContext val = new ILContext(new DynamicMethodDefinition(targetMethod).Definition);
			ILCursor val2 = new ILCursor(val);
			Type type;
			if (((MemberReference)((MethodReference)val2.Method).ReturnType).Name.StartsWith("UniTask"))
			{
				type = ReflectionHelper.ResolveReflection(((VariableReference)val2.Body.Variables[0]).VariableType);
				if (!type.Name.Contains(targetMethod.Name))
				{
					throw new ArgumentException("Unexpected type name " + type.Name + ", should contain " + targetMethod.Name);
				}
			}
			else
			{
				MethodReference enumeratorCtor = null;
				val2.GotoNext(new Func<Instruction, bool>[1]
				{
					(Instruction instruction) => ILPatternMatchingExt.MatchNewobj(instruction, ref enumeratorCtor)
				});
				if (enumeratorCtor == null)
				{
					throw new ArgumentNullException("enumeratorCtor");
				}
				if (((MemberReference)enumeratorCtor).Name != ".ctor")
				{
					throw new ArgumentException("Unexpected method name " + ((MemberReference)enumeratorCtor).Name + ", should be .ctor", "enumeratorCtor");
				}
				type = ReflectionHelper.ResolveReflection(((MemberReference)enumeratorCtor).DeclaringType);
			}
			MethodInfo method = type.GetMethod("MoveNext", AccessTools.all);
			if (method == null)
			{
				throw new ArgumentNullException("movenext");
			}
			KoikatuAPI.Logger.LogDebug((object)("GetMoveNext found [" + GeneralExtensions.FullDescription((MethodBase)method) + "] for [" + GeneralExtensions.FullDescription(targetMethod) + "]"));
			return method;
		}

		/// <summary>
		/// Used to patch coroutines/IEnumerator methods and async UniTask methods.
		/// This will method automatically find the compiler-generated MoveNext method that contains the coroutine code and apply patches on that. The method you patch must return an IEnumerator or an UniTask.
		/// Warning: Postfix patches will not work as expected, they might be fired after every iteration. Prefix is practically the same as prefixing the entry method. It's best to only use transpliers with this method.
		/// Note: When writing transpliers you might want to turn off the "Decompiler\Decompile enumerators/async" settings in DnSpy so that you can see the real code.
		/// </summary>
		/// <inheritdoc cref="M:HarmonyLib.Harmony.Patch(System.Reflection.MethodBase,HarmonyLib.HarmonyMethod,HarmonyLib.HarmonyMethod,HarmonyLib.HarmonyMethod,HarmonyLib.HarmonyMethod,HarmonyLib.HarmonyMethod)" />
		public static MethodInfo PatchMoveNext(this Harmony harmonyInstance, MethodBase original, HarmonyMethod prefix = null, HarmonyMethod postfix = null, HarmonyMethod transpiler = null, HarmonyMethod finalizer = null, HarmonyMethod ilmanipulator = null)
		{
			MethodInfo moveNext = GetMoveNext(original);
			return harmonyInstance.Patch((MethodBase)moveNext, prefix, postfix, transpiler, finalizer, ilmanipulator);
		}

		/// <summary>
		/// Create a coroutine that is the same as the supplied coroutine, but will stop early if <see cref="P:KKAPI.KoikatuAPI.IsQuitting" /> is <c>true</c>.
		/// If the coroutine returns another coroutine, the <see cref="P:KKAPI.KoikatuAPI.IsQuitting" /> check only runs on the topmost one. Use <see cref="M:KKAPI.Utilities.CoroutineUtils.FlattenCo(System.Collections.IEnumerator)" /> if that's an issue.
		/// </summary>
		public static IEnumerator StopCoOnQuit(this IEnumerator enumerator)
		{
			while (!KoikatuAPI.IsQuitting && enumerator.MoveNext())
			{
				yield return enumerator.Current;
			}
		}

		/// <summary>
		/// Create a coroutine that waits until the task completes.
		/// Use AppendCo to run code after the task has finished.
		/// </summary>
		public static IEnumerator WaitForFinishCo(this UniTask uniTask)
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			IUniTaskSource source = uniTask.source;
			if (source != null)
			{
				while ((int)source.UnsafeGetStatus() > 0)
				{
					yield return null;
				}
			}
		}
	}
	/// <summary>
	/// Utility methods for working with H Scenes / main game.
	/// </summary>
	public static class HSceneUtils
	{
		public static Heroine GetLeadingHeroine(this HFlag hFlag)
		{
			if ((Object)(object)hFlag == (Object)null)
			{
				throw new ArgumentNullException("hFlag");
			}
			return hFlag.lstHeroine[hFlag.GetLeadingHeroineId()];
		}

		public static Heroine GetLeadingHeroine(this HSprite hSprite)
		{
			if ((Object)(object)hSprite == (Object)null)
			{
				throw new ArgumentNullException("hSprite");
			}
			return hSprite.flags.GetLeadingHeroine();
		}

		public static int GetLeadingHeroineId(this HFlag hFlag)
		{
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Invalid comparison between Unknown and I4
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Invalid comparison between Unknown and I4
			if ((Object)(object)hFlag == (Object)null)
			{
				throw new ArgumentNullException("hFlag");
			}
			if ((int)hFlag.mode != 6 && (int)hFlag.mode != 7)
			{
				return 0;
			}
			return hFlag.nowAnimationInfo.id % 2;
		}

		public static int GetLeadingHeroineId(this HSprite hSprite)
		{
			if ((Object)(object)hSprite == (Object)null)
			{
				throw new ArgumentNullException("hSprite");
			}
			return hSprite.flags.GetLeadingHeroineId();
		}

		public static bool IsSonyu(this HFlag hFlag)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Invalid comparison between Unknown and I4
			//IL_000a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Invalid comparison between Unknown and I4
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Invalid comparison between Unknown and I4
			if ((int)hFlag.mode != 2 && (int)hFlag.mode != 7)
			{
				return (int)hFlag.mode == 9;
			}
			return true;
		}

		public static bool IsHoushi(this HFlag hFlag)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Invalid comparison between Unknown and I4
			//IL_000a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Invalid comparison between Unknown and I4
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_0019: Invalid comparison between Unknown and I4
			if ((int)hFlag.mode != 1 && (int)hFlag.mode != 6)
			{
				return (int)hFlag.mode == 8;
			}
			return true;
		}
	}
	/// <summary>
	/// Utility methods for working with IMGUI / OnGui.
	/// </summary>
	public static class IMGUIUtils
	{
		private static bool _resizeHandleClicked;

		private static Vector3 _resizeClickedPosition;

		private static Rect _resizeOriginalWindow;

		private static int _resizeCurrentWindowId;

		private static GUIStyle _tooltipStyle;

		private static GUIContent _tooltipContent;

		private static Texture2D _tooltipBackground;

		/// <summary>
		/// Empty GUILayoutOption array. You can use this instead of nothing to avoid allocations.
		/// For example: <code>GUILayout.Label("Hello world!", IMGUIUtils.EmptyLayoutOptions);</code>
		/// At that point you might also want to use GUIContent (created once and stored) instead of string.
		/// </summary>
		public static GUILayoutOption[] EmptyLayoutOptions = (GUILayoutOption[])(object)new GUILayoutOption[0];

		internal static bool ColorFilterAffectsImgui => false;

		/// <summary>
		/// A custom GUISkin with a solid background, sharper edges and less padding.
		/// The skin background color is adjusted to the game (if its color filter affects imgui layer).
		/// Warning: Only use inside OnGUI or things might break.
		/// </summary>
		public static GUISkin SolidBackgroundGuiSkin => InterfaceMaker.CustomSkin;

		private static Texture2D SolidBoxTex { get; set; }

		/// <summary>
		/// Draw a gray non-transparent GUI.Box at the specified rect. Use before a GUI.Window or other controls to get rid of 
		/// the default transparency and make the GUI easier to read.
		/// <example>
		/// IMGUIUtils.DrawSolidBox(screenRect);
		/// GUILayout.Window(362, screenRect, TreeWindow, "Select character folder");
		/// </example>
		/// </summary>
		public static void DrawSolidBox(Rect boxRect)
		{
			//IL_0062: Unknown result type (might be due to invalid IL or missing references)
			//IL_0068: Unknown result type (might be due to invalid IL or missing references)
			//IL_006d: Unknown result type (might be due to invalid IL or missing references)
			//IL_006e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0073: Unknown result type (might be due to invalid IL or missing references)
			//IL_0083: Expected O, but got Unknown
			//IL_0088: Expected O, but got Unknown
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			//IL_0017: Expected O, but got Unknown
			//IL_0046: Unknown result type (might be due to invalid IL or missing references)
			//IL_0030: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)SolidBoxTex == (Object)null)
			{
				Texture2D val = new Texture2D(1, 1, (TextureFormat)5, false);
				val.SetPixel(0, 0, ColorFilterAffectsImgui ? new Color(0.84f, 0.84f, 0.84f) : new Color(0.4f, 0.4f, 0.4f));
				val.Apply();
				SolidBoxTex = val;
				Object.DontDestroyOnLoad((Object)(object)val);
			}
			GUI.Box(boxRect, GUIContent.none, new GUIStyle
			{
				normal = new GUIStyleState
				{
					background = SolidBoxTex
				}
			});
		}

		/// <summary>
		/// Block input from going through to the game/canvases if the mouse cursor is within the specified Rect.
		/// Use after a GUI.Window call or the window will not be able to get the inputs either.
		/// <example>
		/// GUILayout.Window(362, screenRect, TreeWindow, "Select character folder");
		/// Utils.EatInputInRect(screenRect);
		/// </example>
		/// </summary>
		/// <param name="eatRect"></param>
		public static void EatInputInRect(Rect eatRect)
		{
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			if (((Rect)(ref eatRect)).Contains(new Vector2(Input.mousePosition.x, (float)Screen.height - Input.mousePosition.y)))
			{
				Input.ResetInputAxes();
			}
		}

		/// <summary>
		/// Draw a label with an outline
		/// </summary>
		/// <param name="rect">Size of the control</param>
		/// <param name="text">Text of the label</param>
		/// <param name="style">Style to be applied to the label</param>
		/// <param name="txtColor">Color of the text</param>
		/// <param name="outlineColor">Color of the outline</param>
		/// <param name="outlineThickness">Thickness of the outline in pixels</param>
		public static void DrawLabelWithOutline(Rect rect, string text, GUIStyle style, Color txtColor, Color outlineColor, int outlineThickness)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Unknown result type (might be due to invalid IL or missing references)
			//IL_001f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_0027: Unknown result type (might be due to invalid IL or missing references)
			//IL_004c: Unknown result type (might be due to invalid IL or missing references)
			//IL_008e: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
			//IL_0112: Unknown result type (might be due to invalid IL or missing references)
			//IL_0143: Unknown result type (might be due to invalid IL or missing references)
			//IL_0149: Unknown result type (might be due to invalid IL or missing references)
			//IL_014f: Unknown result type (might be due to invalid IL or missing references)
			//IL_015d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0163: Unknown result type (might be due to invalid IL or missing references)
			Color textColor = style.normal.textColor;
			Color color = GUI.color;
			style.normal.textColor = outlineColor;
			GUI.color = outlineColor;
			Rect val = rect;
			((Rect)(ref rect)).x = ((Rect)(ref rect)).x - (float)outlineThickness;
			((Rect)(ref rect)).y = ((Rect)(ref rect)).y - (float)outlineThickness;
			float x;
			while (true)
			{
				x = ((Rect)(ref rect)).x;
				((Rect)(ref rect)).x = x + 1f;
				if (!(x < ((Rect)(ref val)).x + (float)outlineThickness))
				{
					break;
				}
				GUI.Label(rect, text, style);
			}
			x = ((Rect)(ref rect)).x;
			((Rect)(ref rect)).x = x - 1f;
			while (true)
			{
				x = ((Rect)(ref rect)).y;
				((Rect)(ref rect)).y = x + 1f;
				if (!(x < ((Rect)(ref val)).y + (float)outlineThickness))
				{
					break;
				}
				GUI.Label(rect, text, style);
			}
			x = ((Rect)(ref rect)).y;
			((Rect)(ref rect)).y = x - 1f;
			while (true)
			{
				x = ((Rect)(ref rect)).x;
				((Rect)(ref rect)).x = x - 1f;
				if (!(x > ((Rect)(ref val)).x - (float)outlineThickness))
				{
					break;
				}
				GUI.Label(rect, text, style);
			}
			x = ((Rect)(ref rect)).x;
			((Rect)(ref rect)).x = x + 1f;
			while (true)
			{
				x = ((Rect)(ref rect)).y;
				((Rect)(ref rect)).y = x - 1f;
				if (!(x > ((Rect)(ref val)).y - (float)outlineThickness))
				{
					break;
				}
				GUI.Label(rect, text, style);
			}
			style.normal.textColor = txtColor;
			GUI.color = txtColor;
			GUI.Label(val, text, style);
			style.normal.textColor = textColor;
			GUI.color = color;
		}

		/// <summary>
		/// Draw a label with a shadow
		/// </summary>        
		/// <param name="rect">Size of the control</param>
		/// <param name="content">Contents of the label</param>
		/// <param name="style">Style to be applied to the label</param>
		/// <param name="txtColor">Color of the outline</param>
		/// <param name="shadowColor">Color of the text</param>
		/// <param name="shadowOffset">Offset of the shadow in pixels</param>
		public static void DrawLabelWithShadow(Rect rect, GUIContent content, GUIStyle style, Color txtColor, Color shadowColor, Vector2 shadowOffset)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			//IL_0021: Unknown result type (might be due to invalid IL or missing references)
			//IL_0036: Unknown result type (might be due to invalid IL or missing references)
			//IL_0043: Unknown result type (might be due to invalid IL or missing references)
			//IL_0051: Unknown result type (might be due to invalid IL or missing references)
			//IL_005f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0074: Unknown result type (might be due to invalid IL or missing references)
			//IL_0081: Unknown result type (might be due to invalid IL or missing references)
			//IL_008f: Unknown result type (might be due to invalid IL or missing references)
			Color textColor = style.normal.textColor;
			style.normal.textColor = shadowColor;
			((Rect)(ref rect)).x = ((Rect)(ref rect)).x + shadowOffset.x;
			((Rect)(ref rect)).y = ((Rect)(ref rect)).y + shadowOffset.y;
			GUI.Label(rect, content, style);
			style.normal.textColor = txtColor;
			((Rect)(ref rect)).x = ((Rect)(ref rect)).x - shadowOffset.x;
			((Rect)(ref rect)).y = ((Rect)(ref rect)).y - shadowOffset.y;
			GUI.Label(rect, content, style);
			style.normal.textColor = textColor;
		}

		/// <inheritdoc cref="M:KKAPI.Utilities.IMGUIUtils.DrawLabelWithShadow(UnityEngine.Rect,UnityEngine.GUIContent,UnityEngine.GUIStyle,UnityEngine.Color,UnityEngine.Color,UnityEngine.Vector2)" />
		public static void DrawLayoutLabelWithShadow(GUIContent content, GUIStyle style, Color txtColor, Color shadowColor, Vector2 direction, params GUILayoutOption[] options)
		{
			//IL_0004: Unknown result type (might be due to invalid IL or missing references)
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			DrawLabelWithShadow(GUILayoutUtility.GetRect(content, style, options), content, style, txtColor, shadowColor, direction);
		}

		/// <inheritdoc cref="M:KKAPI.Utilities.IMGUIUtils.DrawLabelWithShadow(UnityEngine.Rect,UnityEngine.GUIContent,UnityEngine.GUIStyle,UnityEngine.Color,UnityEngine.Color,UnityEngine.Vector2)" />
		public static bool DrawButtonWithShadow(Rect r, GUIContent content, GUIStyle style, float shadowAlpha, Vector2 direction)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Expected O, but got Unknown
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			//IL_003b: Unknown result type (might be due to invalid IL or missing references)
			//IL_005a: Unknown result type (might be due to invalid IL or missing references)
			//IL_004d: Unknown result type (might be due to invalid IL or missing references)
			//IL_005f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0060: Unknown result type (might be due to invalid IL or missing references)
			//IL_0063: Unknown result type (might be due to invalid IL or missing references)
			//IL_0074: Unknown result type (might be due to invalid IL or missing references)
			//IL_0079: Unknown result type (might be due to invalid IL or missing references)
			GUIStyle val = new GUIStyle(style);
			val.normal.background = null;
			val.hover.background = null;
			val.active.background = null;
			bool result = GUI.Button(r, content, style);
			Color txtColor = (((Rect)(ref r)).Contains(Event.current.mousePosition) ? val.hover.textColor : val.normal.textColor);
			DrawLabelWithShadow(r, content, val, txtColor, new Color(0f, 0f, 0f, shadowAlpha), direction);
			return result;
		}

		/// <inheritdoc cref="M:KKAPI.Utilities.IMGUIUtils.DrawLabelWithShadow(UnityEngine.Rect,UnityEngine.GUIContent,UnityEngine.GUIStyle,UnityEngine.Color,UnityEngine.Color,UnityEngine.Vector2)" />
		public static bool DrawLayoutButtonWithShadow(GUIContent content, GUIStyle style, float shadowAlpha, Vector2 direction, params GUILayoutOption[] options)
		{
			//IL_0004: Unknown result type (might be due to invalid IL or missing references)
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			return DrawButtonWithShadow(GUILayoutUtility.GetRect(content, style, options), content, style, shadowAlpha, direction);
		}

		/// <summary>
		/// Handle both dragging and resizing of OnGUI windows.
		/// Use this instead of GUI.DragWindow(), don't use both at the same time.
		/// To use, place this at the end of your Window method: _windowRect = IMGUIUtils.DragResizeWindow(windowId, _windowRect);
		/// </summary>
		/// <param name="windowId">The ID passed to your window method</param>
		/// <param name="windowRect">The rect of your window. Make sure to set it to the result of this method</param>
		public static Rect DragResizeWindow(int windowId, Rect windowRect)
		{
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_0049: Unknown result type (might be due to invalid IL or missing references)
			//IL_0052: Unknown result type (might be due to invalid IL or missing references)
			//IL_005e: Unknown result type (might be due to invalid IL or missing references)
			//IL_005f: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
			//IL_0129: Unknown result type (might be due to invalid IL or missing references)
			//IL_0150: Unknown result type (might be due to invalid IL or missing references)
			//IL_0152: Unknown result type (might be due to invalid IL or missing references)
			//IL_0159: Unknown result type (might be due to invalid IL or missing references)
			//IL_015f: Invalid comparison between Unknown and I4
			//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
			//IL_00cc: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
			//IL_018a: Unknown result type (might be due to invalid IL or missing references)
			GUI.Box(new Rect(((Rect)(ref windowRect)).width - 13f, ((Rect)(ref windowRect)).height - 13f, 13f, 13f), GUIContent.none);
			if (_resizeCurrentWindowId != 0 && _resizeCurrentWindowId != windowId)
			{
				return windowRect;
			}
			Vector3 mousePosition = Input.mousePosition;
			mousePosition.y = (float)Screen.height - mousePosition.y;
			Rect val = windowRect;
			Rect val2 = default(Rect);
			((Rect)(ref val2))..ctor(((Rect)(ref val)).x + ((Rect)(ref val)).width - 25f, ((Rect)(ref val)).y + ((Rect)(ref val)).height - 25f, 25f, 25f);
			if ((int)Event.current.type == 0 && Event.current.button == 0 && ((Rect)(ref val2)).Contains(mousePosition))
			{
				_resizeHandleClicked = true;
				_resizeClickedPosition = mousePosition;
				_resizeOriginalWindow = val;
				_resizeCurrentWindowId = windowId;
			}
			if (_resizeHandleClicked)
			{
				Rect val3 = val;
				((Rect)(ref val3)).width = Mathf.Clamp(((Rect)(ref _resizeOriginalWindow)).width + (mousePosition.x - _resizeClickedPosition.x), 100f, (float)Screen.width);
				((Rect)(ref val3)).height = Mathf.Clamp(((Rect)(ref _resizeOriginalWindow)).height + (mousePosition.y - _resizeClickedPosition.y), 100f, (float)Screen.height);
				windowRect = val3;
				if ((int)Event.current.type == 1 && Event.current.button == 0)
				{
					_resizeHandleClicked = false;
					_resizeCurrentWindowId = 0;
				}
			}
			else
			{
				GUI.DragWindow();
			}
			return windowRect;
		}

		/// <summary>
		/// Handle both dragging and resizing of OnGUI windows, as well as eat mouse inputs when cursor is over the window.
		/// Use this instead of <see cref="M:UnityEngine.GUI.DragWindow(UnityEngine.Rect)" /> and <see cref="M:KKAPI.Utilities.IMGUIUtils.EatInputInRect(UnityEngine.Rect)" />. Don't use these methods at the same time as DragResizeEatWindow.
		/// To use, place this at the end of your Window method: _windowRect = IMGUIUtils.DragResizeEatWindow(windowId, _windowRect);
		/// </summary>
		/// <param name="windowId">The ID passed to your window method</param>
		/// <param name="windowRect">The rect of your window. Make sure to set it to the result of this method</param>
		public static Rect DragResizeEatWindow(int windowId, Rect windowRect)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0002: Unknown result type (might be due to invalid IL or missing references)
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_0008: Unknown result type (might be due to invalid IL or missing references)
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			Rect val = DragResizeWindow(windowId, windowRect);
			EatInputInRect(val);
			return val;
		}

		/// <summary>
		/// Display a tooltip for any GUIContent with the tootlip property set in a given window.
		/// To use, place this at the end of your Window method: IMGUIUtils.DrawTooltip(_windowRect);
		/// </summary>
		/// <param name="area">Area where the tooltip can appear</param>
		/// <param name="tooltipWidth">Minimum width of the tooltip, can't be larger than area's width</param>
		public static void DrawTooltip(Rect area, int tooltipWidth = 400)
		{
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_002a: Expected O, but got Unknown
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			//IL_0045: Unknown result type (might be due to invalid IL or missing references)
			//IL_004a: Unknown result type (might be due to invalid IL or missing references)
			//IL_004b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			//IL_0051: Unknown result type (might be due to invalid IL or missing references)
			//IL_005b: Unknown result type (might be due to invalid IL or missing references)
			//IL_006b: Expected O, but got Unknown
			//IL_006b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0072: Unknown result type (might be due to invalid IL or missing references)
			//IL_007e: Expected O, but got Unknown
			//IL_007e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0088: Expected O, but got Unknown
			//IL_017a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0192: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
			//IL_01de: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
			//IL_01fb: Unknown result type (might be due to invalid IL or missing references)
			if (!string.IsNullOrEmpty(GUI.tooltip))
			{
				if ((Object)(object)_tooltipBackground == (Object)null)
				{
					_tooltipBackground = new Texture2D(1, 1, (TextureFormat)5, false);
					_tooltipBackground.SetPixel(0, 0, Color.black);
					_tooltipBackground.Apply();
					_tooltipStyle = new GUIStyle
					{
						normal = new GUIStyleState
						{
							textColor = Color.white,
							background = _tooltipBackground
						},
						wordWrap = true,
						alignment = (TextAnchor)4
					};
					_tooltipContent = new GUIContent();
				}
				string[] source = GUI.tooltip.Split('\n');
				string text = source.OrderByDescending((string l) => l.Length).First();
				_tooltipContent.text = text;
				float num = default(float);
				float num2 = default(float);
				_tooltipStyle.CalcMinMaxWidth(_tooltipContent, ref num, ref num2);
				int num3 = (int)((Rect)(ref area)).width;
				if (num2 > (float)num3)
				{
					num2 = num3;
				}
				if (tooltipWidth > num3)
				{
					tooltipWidth = num3;
				}
				_tooltipContent.text = GUI.tooltip;
				float num4 = _tooltipStyle.CalcHeight(_tooltipContent, (float)tooltipWidth) + 10f;
				float num5 = num4 / ((Rect)(ref area)).height;
				float num6 = (float)num3 * (num5 + 0.05f);
				if (num6 > (float)tooltipWidth)
				{
					tooltipWidth = Mathf.Min((int)num2, (int)num6);
					num4 = _tooltipStyle.CalcHeight(_tooltipContent, (float)tooltipWidth) + 10f;
				}
				Event current = Event.current;
				float num7 = ((current.mousePosition.x + (float)tooltipWidth > ((Rect)(ref area)).width) ? (((Rect)(ref area)).width - (float)tooltipWidth) : current.mousePosition.x);
				float num8 = ((current.mousePosition.y + 25f + num4 > ((Rect)(ref area)).height) ? (current.mousePosition.y - num4 - 15f) : (current.mousePosition.y + 25f));
				GUI.Box(new Rect(num7, num8, (float)tooltipWidth, num4), GUI.tooltip, _tooltipStyle);
			}
		}

		/// <summary>
		/// For use inside OnGUI immediately after a GUI.Button click (within the if block) to check which mouse button was used.
		/// </summary>
		public static bool IsMouseWheelClick()
		{
			return Event.current.button == 2;
		}

		/// <summary>
		/// For use inside OnGUI immediately after a GUI.Button click (within the if block) to check which mouse button was used.
		/// </summary>
		public static bool IsMouseRightClick()
		{
			return Event.current.button == 1;
		}
	}
	internal static class InterfaceMaker
	{
		private static Texture2D _boxBackground;

		private static Texture2D _winBackground;

		private static GUISkin _customSkin;

		public static GUISkin CustomSkin
		{
			get
			{
				if ((Object)(object)_customSkin == (Object)null)
				{
					try
					{
						KoikatuAPI.Logger.LogDebug((object)"Instantiating custom GUISkin");
						_customSkin = CreateSkin(IMGUIUtils.ColorFilterAffectsImgui);
					}
					catch (Exception ex)
					{
						KoikatuAPI.Logger.LogWarning((object)("Could not load custom GUISkin - " + ex.Message));
						_customSkin = GUI.skin;
					}
				}
				return _customSkin;
			}
		}

		private static GUISkin CreateSkin(bool lightVersion)
		{
			//IL_006d: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00dd: Expected O, but got Unknown
			//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f5: Expected O, but got Unknown
			//IL_0100: Unknown result type (might be due to invalid IL or missing references)
			//IL_0114: Unknown result type (might be due to invalid IL or missing references)
			//IL_011e: Expected O, but got Unknown
			//IL_0129: Unknown result type (might be due to invalid IL or missing references)
			//IL_013e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0153: Unknown result type (might be due to invalid IL or missing references)
			GUISkin val = Object.Instantiate<GUISkin>(GUI.skin);
			Object.DontDestroyOnLoad((Object)(object)val);
			_boxBackground = ResourceUtils.GetEmbeddedResource(lightVersion ? "guisharp-box-light.png" : "guisharp-box.png").LoadTexture((TextureFormat)5);
			Object.DontDestroyOnLoad((Object)(object)_boxBackground);
			val.box.onNormal.background = null;
			val.box.normal.background = _boxBackground;
			val.box.normal.textColor = Color.white;
			_winBackground = ResourceUtils.GetEmbeddedResource(lightVersion ? "guisharp-window-light.png" : "guisharp-window.png").LoadTexture((TextureFormat)5);
			Object.DontDestroyOnLoad((Object)(object)_winBackground);
			val.window.onNormal.background = null;
			val.window.normal.background = _winBackground;
			val.window.padding = new RectOffset(6, 6, 22, 6);
			val.window.border = new RectOffset(10, 10, 20, 10);
			val.window.normal.textColor = Color.white;
			val.button.padding = new RectOffset(4, 4, 3, 3);
			val.button.normal.textColor = Color.white;
			val.textField.normal.textColor = Color.white;
			val.label.normal.textColor = Color.white;
			return val;
		}
	}
	/// <summary>
	/// Provides information about system memory status
	/// </summary>
	public static class MemoryInfo
	{
		/// <summary>
		/// contains information about the current state of both physical and virtual memory, including extended memory
		/// </summary>
		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
		public class MEMORYSTATUSEX
		{
			/// <summary>
			/// Size of the structure, in bytes. You must set this member before calling GlobalMemoryStatusEx.
			/// </summary>
			public uint dwLength;

			/// <summary>
			/// Number between 0 and 100 that specifies the approximate percentage of physical memory that is in use (0 indicates no memory use and 100 indicates full memory use).
			/// </summary>
			public uint dwMemoryLoad;

			/// <summary>
			/// Total size of physical memory, in bytes.
			/// </summary>
			public ulong ullTotalPhys;

			/// <summary>
			/// Size of physical memory available, in bytes.
			/// </summary>
			public ulong ullAvailPhys;

			/// <summary>
			/// Size of the committed memory limit, in bytes. This is physical memory plus the size of the page file, minus a small overhead.
			/// </summary>
			public ulong ullTotalPageFile;

			/// <summary>
			/// Size of available memory to commit, in bytes. The limit is ullTotalPageFile.
			/// </summary>
			public ulong ullAvailPageFile;

			/// <summary>
			/// Total size of the user mode portion of the virtual address space of the calling process, in bytes.
			/// </summary>
			public ulong ullTotalVirtual;

			/// <summary>
			/// Size of unreserved and uncommitted memory in the user mode portion of the virtual address space of the calling process, in bytes.
			/// </summary>
			public ulong ullAvailVirtual;

			/// <summary>
			/// Size of unreserved and uncommitted memory in the extended portion of the virtual address space of the calling process, in bytes.
			/// </summary>
			public ulong ullAvailExtendedVirtual;

			/// <summary>
			/// Initializes a new instance of the <see cref="T:MEMORYSTATUSEX" /> class.
			/// </summary>
			public MEMORYSTATUSEX()
			{
				dwLength = (uint)Marshal.SizeOf(typeof(MEMORYSTATUSEX));
			}
		}

		/// <summary>
		/// Can return null if the call fails for whatever reason
		/// </summary>
		public static MEMORYSTATUSEX GetCurrentStatus()
		{
			try
			{
				MEMORYSTATUSEX mEMORYSTATUSEX = new MEMORYSTATUSEX();
				if (GlobalMemoryStatusEx(mEMORYSTATUSEX))
				{
					return mEMORYSTATUSEX;
				}
				return null;
			}
			catch (Exception value)
			{
				Console.WriteLine(value);
				return null;
			}
		}

		[DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
		[return: MarshalAs(UnmanagedType.Bool)]
		private static extern bool GlobalMemoryStatusEx([In][Out] MEMORYSTATUSEX lpBuffer);
	}
	/// <summary>
	/// Additions to the UniRx IObservable extension methods
	/// </summary>
	public static class ObservableExtensions
	{
		/// <summary>
		/// Get an observable that triggers on every OnGUI call on this gameObject
		/// </summary>
		public static IObservable<Unit> OnGUIAsObservable(this Component component)
		{
			if (!((Object)(object)component == (Object)null))
			{
				return NullCheck.GetOrAddComponent<ObservableOnGUITrigger>(component).OnGUIAsObservable();
			}
			return Observable.Empty<Unit>();
		}

		/// <inheritdoc cref="M:KKAPI.Utilities.ObservableExtensions.OnGUIAsObservable(UnityEngine.Component)" />
		public static IObservable<Unit> OnGUIAsObservable(this Transform transform)
		{
			if (!((Object)(object)transform == (Object)null))
			{
				return NullCheck.GetOrAddComponent<ObservableOnGUITrigger>((Component)(object)transform).OnGUIAsObservable();
			}
			return Observable.Empty<Unit>();
		}

		/// <inheritdoc cref="M:KKAPI.Utilities.ObservableExtensions.OnGUIAsObservable(UnityEngine.Component)" />
		public static IObservable<Unit> OnGUIAsObservable(this GameObject gameObject)
		{
			if (!((Object)(object)gameObject == (Object)null))
			{
				return NullCheck.GetOrAddComponent<ObservableOnGUITrigger>(gameObject).OnGUIAsObservable();
			}
			return Observable.Empty<Unit>();
		}
	}
	/// <summary>
	/// Trigger component that implements <see cref="M:KKAPI.Utilities.ObservableExtensions.OnGUIAsObservable(UnityEngine.Component)" />
	/// </summary>
	[DisallowMultipleComponent]
	public class ObservableOnGUITrigger : ObservableTriggerBase
	{
		private Subject<Unit> _onGui;

		private void OnGUI()
		{
			//IL_000b: Unknown result type (might be due to invalid IL or missing references)
			_onGui?.OnNext(Unit.Default);
		}

		/// <summary>
		/// Get observable that triggers every time this component's OnGUI is called
		/// </summary>
		public IObservable<Unit> OnGUIAsObservable()
		{
			return (IObservable<Unit>)(_onGui ?? (_onGui = new Subject<Unit>()));
		}

		/// <inheritdoc />
		public override void RaiseOnCompletedOnDestroy()
		{
			_onGui?.OnCompleted();
		}
	}
	/// <summary>
	/// Read-only dictionary wrapper. Will protect the base dictionary from being changed.
	/// Warning: Any reference types inside the dictionary can still be modified.
	/// </summary>
	/// <inheritdoc />
	public class ReadOnlyDictionary<TKey, TValue> : IDictionary<TKey, TValue>, ICollection<KeyValuePair<TKey, TValue>>, IEnumerable<KeyValuePair<TKey, TValue>>, IEnumerable
	{
		private readonly IDictionary<TKey, TValue> _dictionary;

		public ICollection<TKey> Keys => _dictionary.Keys;

		public ICollection<TValue> Values => _dictionary.Values;

		public TValue this[TKey key] => _dictionary[key];

		TValue IDictionary<TKey, TValue>.this[TKey key]
		{
			get
			{
				return this[key];
			}
			set
			{
				throw ReadOnlyException();
			}
		}

		public int Count => _dictionary.Count;

		public bool IsReadOnly => true;

		/// <summary>
		/// Create a new wrapper around the specified dictionary
		/// </summary>
		public ReadOnlyDictionary(IDictionary<TKey, TValue> dictionary)
		{
			_dictionary = dictionary;
		}

		void IDictionary<TKey, TValue>.Add(TKey key, TValue value)
		{
			throw ReadOnlyException();
		}

		public bool ContainsKey(TKey key)
		{
			return _dictionary.ContainsKey(key);
		}

		bool IDictionary<TKey, TValue>.Remove(TKey key)
		{
			throw ReadOnlyException();
		}

		public bool TryGetValue(TKey key, out TValue value)
		{
			return _dictionary.TryGetValue(key, out value);
		}

		void ICollection<KeyValuePair<TKey, TValue>>.Add(KeyValuePair<TKey, TValue> item)
		{
			throw ReadOnlyException();
		}

		void ICollection<KeyValuePair<TKey, TValue>>.Clear()
		{
			throw ReadOnlyException();
		}

		public bool Contains(KeyValuePair<TKey, TValue> item)
		{
			return _dictionary.Contains(item);
		}

		public void CopyTo(KeyValuePair<TKey, TValue>[] array, int arrayIndex)
		{
			_dictionary.CopyTo(array, arrayIndex);
		}

		bool ICollection<KeyValuePair<TKey, TValue>>.Remove(KeyValuePair<TKey, TValue> item)
		{
			throw ReadOnlyException();
		}

		public IEnumerator<KeyValuePair<TKey, TValue>> GetEnumerator()
		{
			return _dictionary.GetEnumerator();
		}

		IEnumerator IEnumerable.GetEnumerator()
		{
			return GetEnumerator();
		}

		private static Exception ReadOnlyException()
		{
			return new NotSupportedException("This dictionary is read-only");
		}
	}
	/// <summary>
	/// Utility methods for working with embedded resources.
	/// </summary>
	public static class ResourceUtils
	{
		/// <summary>
		/// Read all bytes starting at current position and ending at the end of the stream.
		/// </summary>
		public static byte[] ReadAllBytes(this Stream input)
		{
			byte[] array = new byte[16384];
			using MemoryStream memoryStream = new MemoryStream();
			int count;
			while ((count = input.Read(array, 0, array.Length)) > 0)
			{
				memoryStream.Write(array, 0, count);
			}
			return memoryStream.ToArray();
		}

		/// <summary>
		/// Get a file set as "Embedded Resource" from the assembly that is calling this code, or optionally from a specified assembly.
		/// The filename is matched to the end of the resource path, no need to give the full path.
		/// If 0 or more than 1 resources match the provided filename, an exception is thrown.
		/// For example if you have a file "ProjectRoot\Resources\icon.png" set as "Embedded Resource", you can use this to load it by
		/// doing <code>GetEmbeddedResource("icon.png"), assuming that no other embedded files have the same name.</code>
		/// </summary>
		/// <exception cref="T:System.IO.IOException">Thrown if none or more than one resources were found matching the given resourceFileName</exception>
		public static byte[] GetEmbeddedResource(string resourceFileName, Assembly containingAssembly = null)
		{
			bool flag = false;
			if (containingAssembly == null)
			{
				containingAssembly = Assembly.GetCallingAssembly();
				flag = true;
			}
			List<string> list = (from str in containingAssembly.GetManifestResourceNames()
				where str.EndsWith(resourceFileName)
				select str).Take(2).ToList();
			if (list.Count == 0 && flag)
			{
				Assembly assembly = containingAssembly;
				containingAssembly = new StackFrame(1).GetMethod().DeclaringType.Assembly;
				if (assembly != containingAssembly)
				{
					list = (from str in containingAssembly.GetManifestResourceNames()
						where str.EndsWith(resourceFileName)
						select str).Take(2).ToList();
					if (list.Count == 0)
					{
						throw new IOException($"Could not find resource with name {resourceFileName} inside assembly {containingAssembly} or {assembly} - make sure the name and assembly are correct. Two assemblies were checked likely because your method has been harmony patched");
					}
				}
			}
			if (list.Count == 0)
			{
				throw new IOException($"Could not find resource with name {list} inside assembly {containingAssembly} - make sure the name and assembly are correct");
			}
			if (list.Count == 2)
			{
				throw new IOException($"Found more than one resource with name {list} inside assembly {containingAssembly} - include more of the path in the name to make it not ambiguous");
			}
			using Stream stream = containingAssembly.GetManifestResourceStream(list[0]);
			return (stream ?? throw new InvalidOperationException($"The resource {resourceFileName} was not found inside assembly {containingAssembly} or it failed to load")).ReadAllBytes();
		}
	}
	/// <summary>
	/// Utility methods for working with texture objects.
	/// </summary>
	public static class TextureUtils
	{
		/// <summary>
		/// Filtering to use when resizing a texture
		/// </summary>
		public enum ImageFilterMode
		{
			/// <summary>
			/// Nearest pixel, fastest but gets aliased
			/// </summary>
			Nearest,
			/// <summary>
			/// Use bilinear scaling
			/// </summary>
			Biliner,
			/// <summary>
			/// Average of all nearby pixels
			/// </summary>
			Average
		}

		/// <summary>
		/// Copy this texture inside a new editable Texture2D.
		/// </summary>
		/// <param name="tex">Texture to copy</param>
		/// <param name="format">Format of the copy</param>
		/// <param name="mipMaps">Copy has mipmaps</param>
		public static Texture2D ToTexture2D(this Texture tex, TextureFormat format = (TextureFormat)5, bool mipMaps = false)
		{
			//IL_0020: Unknown result type (might be due to invalid IL or missing references)
			//IL_003d: Unknown result type (might be due to invalid IL or missing references)
			//IL_003f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0045: Expected O, but got Unknown
			//IL_005e: Unknown result type (might be due to invalid IL or missing references)
			RenderTexture temporary = RenderTexture.GetTemporary(tex.width, tex.height);
			RenderTexture active = RenderTexture.active;
			RenderTexture.active = temporary;
			GL.Clear(true, true, Color.clear);
			Graphics.Blit(tex, temporary);
			Texture2D val = new Texture2D(tex.width, tex.height, format, mipMaps);
			val.ReadPixels(new Rect(0f, 0f, (float)tex.width, (float)tex.height), 0, 0);
			val.Apply(false);
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
			return val;
		}

		/// <summary>
		/// Create texture from an image stored in a byte array, for example a png file read from disk.
		/// </summary>
		public static Texture2D LoadTexture(this byte[] texBytes, TextureFormat format = (TextureFormat)5, bool mipMaps = false)
		{
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			//IL_0018: Expected O, but got Unknown
			if (texBytes == null)
			{
				throw new ArgumentNullException("texBytes");
			}
			Texture2D val = new Texture2D(2, 2, format, mipMaps);
			ImageConversion.LoadImage(val, texBytes);
			return val;
		}

		/// <summary>
		/// Create a sprite based on this texture.
		/// </summary>
		public static Sprite ToSprite(this Texture2D texture)
		{
			//IL_002d: Unknown result type (might be due to invalid IL or missing references)
			//IL_003c: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)texture == (Object)null)
			{
				throw new ArgumentNullException("texture");
			}
			return Sprite.Create(texture, new Rect(0f, 0f, (float)((Texture)texture).width, (float)((Texture)texture).height), new Vector2(0.5f, 0.5f));
		}

		/// <summary>
		/// Create a resized copy of this texture.
		/// http://blog.collectivemass.com/2014/03/resizing-textures-in-unity/
		/// </summary>
		/// <param name="pSource">Texture to resize</param>
		/// <param name="pFilterMode">How to resize</param>
		/// <param name="pScale">New scale</param>
		public static Texture2D ResizeTexture(this Texture2D pSource, ImageFilterMode pFilterMode, float pScale)
		{
			//IL_0045: Unknown result type (might be due to invalid IL or missing references)
			//IL_004c: Expected O, but got Unknown
			//IL_005f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0067: Unknown result type (might be due to invalid IL or missing references)
			//IL_0077: Unknown result type (might be due to invalid IL or missing references)
			//IL_009b: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
			//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
			//IL_0102: Unknown result type (might be due to invalid IL or missing references)
			//IL_0107: Unknown result type (might be due to invalid IL or missing references)
			//IL_0118: Unknown result type (might be due to invalid IL or missing references)
			//IL_011f: Unknown result type (might be due to invalid IL or missing references)
			//IL_012e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0135: Unknown result type (might be due to invalid IL or missing references)
			//IL_0144: Unknown result type (might be due to invalid IL or missing references)
			//IL_0150: Unknown result type (might be due to invalid IL or missing references)
			//IL_0157: Unknown result type (might be due to invalid IL or missing references)
			//IL_0167: Unknown result type (might be due to invalid IL or missing references)
			//IL_0173: Unknown result type (might be due to invalid IL or missing references)
			//IL_017a: Unknown result type (might be due to invalid IL or missing references)
			//IL_018a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0196: Unknown result type (might be due to invalid IL or missing references)
			//IL_019d: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
			//IL_01b9: Unknown result type (might be due to invalid IL or missing references)
			//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
			//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
			//IL_01de: Unknown result type (might be due to invalid IL or missing references)
			//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
			//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
			//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
			//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
			//IL_0203: Unknown result type (might be due to invalid IL or missing references)
			//IL_0208: Unknown result type (might be due to invalid IL or missing references)
			//IL_0219: Unknown result type (might be due to invalid IL or missing references)
			//IL_0220: Unknown result type (might be due to invalid IL or missing references)
			//IL_0240: Unknown result type (might be due to invalid IL or missing references)
			//IL_0247: Unknown result type (might be due to invalid IL or missing references)
			//IL_025a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0268: Unknown result type (might be due to invalid IL or missing references)
			//IL_026f: Unknown result type (might be due to invalid IL or missing references)
			//IL_028f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0296: Unknown result type (might be due to invalid IL or missing references)
			//IL_02a9: Unknown result type (might be due to invalid IL or missing references)
			//IL_02b9: Unknown result type (might be due to invalid IL or missing references)
			//IL_0315: Unknown result type (might be due to invalid IL or missing references)
			//IL_031a: Unknown result type (might be due to invalid IL or missing references)
			//IL_031f: Unknown result type (might be due to invalid IL or missing references)
			//IL_02d2: Unknown result type (might be due to invalid IL or missing references)
			//IL_02d8: Unknown result type (might be due to invalid IL or missing references)
			//IL_02e4: Unknown result type (might be due to invalid IL or missing references)
			//IL_02e9: Unknown result type (might be due to invalid IL or missing references)
			//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
			Color[] pixels = pSource.GetPixels(0);
			Vector2 val = default(Vector2);
			((Vector2)(ref val))..ctor((float)((Texture)pSource).width, (float)((Texture)pSource).height);
			float num = Mathf.RoundToInt((float)((Texture)pSource).width * pScale);
			float num2 = Mathf.RoundToInt((float)((Texture)pSource).height * pScale);
			Texture2D val2 = new Texture2D((int)num, (int)num2, (TextureFormat)4, false);
			int num3 = (int)num * (int)num2;
			Color[] array = (Color[])(object)new Color[num3];
			Vector2 val3 = default(Vector2);
			((Vector2)(ref val3))..ctor(val.x / num, val.y / num2);
			Vector2 val4 = default(Vector2);
			for (int i = 0; i < num3; i++)
			{
				float num4 = (float)i % num;
				float num5 = Mathf.Floor((float)i / num);
				val4.x = num4 / num * val.x;
				val4.y = num5 / num2 * val.y;
				switch (pFilterMode)
				{
				case ImageFilterMode.Nearest:
				{
					val4.x = Mathf.Round(val4.x);
					val4.y = Mathf.Round(val4.y);
					int num17 = (int)(val4.y * val.x + val4.x);
					array[i] = pixels[num17];
					break;
				}
				case ImageFilterMode.Biliner:
				{
					float num11 = val4.x - Mathf.Floor(val4.x);
					float num12 = val4.y - Mathf.Floor(val4.y);
					int num13 = (int)(Mathf.Floor(val4.y) * val.x + Mathf.Floor(val4.x));
					int num14 = (int)(Mathf.Floor(val4.y) * val.x + Mathf.Ceil(val4.x));
					int num15 = (int)(Mathf.Ceil(val4.y) * val.x + Mathf.Floor(val4.x));
					int num16 = (int)(Mathf.Ceil(val4.y) * val.x + Mathf.Ceil(val4.x));
					array[i] = Color.Lerp(Color.Lerp(pixels[num13], pixels[num14], num11), Color.Lerp(pixels[num15], pixels[num16], num11), num12);
					break;
				}
				case ImageFilterMode.Average:
				{
					int num6 = (int)Mathf.Max(Mathf.Floor(val4.x - val3.x * 0.5f), 0f);
					int num7 = (int)Mathf.Min(Mathf.Ceil(val4.x + val3.x * 0.5f), val.x);
					int num8 = (int)Mathf.Max(Mathf.Floor(val4.y - val3.y * 0.5f), 0f);
					int num9 = (int)Mathf.Min(Mathf.Ceil(val4.y + val3.y * 0.5f), val.y);
					Color val5 = default(Color);
					float num10 = 0f;
					for (int j = num8; j < num9; j++)
					{
						for (int k = num6; k < num7; k++)
						{
							val5 += pixels[(int)((float)j * val.x + (float)k)];
							num10 += 1f;
						}
					}
					array[i] = val5 / num10;
					break;
				}
				}
			}
			val2.SetPixels(array);
			val2.Apply();
			return val2;
		}

		/// <summary>
		/// Gets texture as it is shown by this sprite. If it's not packed then returns the original texture.
		/// If it's packed then this tries to crop out the part that the sprite is supposed to show and return only that.
		/// </summary>
		public static Texture2D GetVisibleTexture(this Sprite spr)
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0022: Unknown result type (might be due to invalid IL or missing references)
			//IL_0027: Unknown result type (might be due to invalid IL or missing references)
			//IL_0033: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Unknown result type (might be due to invalid IL or missing references)
			//IL_0045: Unknown result type (might be due to invalid IL or missing references)
			//IL_004a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0055: Unknown result type (might be due to invalid IL or missing references)
			//IL_005a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0074: Unknown result type (might be due to invalid IL or missing references)
			//IL_007b: Expected O, but got Unknown
			if (spr.packed && (int)spr.packingMode != 0)
			{
				Texture2D val = ((Texture)(object)spr.texture).ToTexture2D((TextureFormat)5);
				Rect textureRect = spr.textureRect;
				int num = (int)((Rect)(ref textureRect)).width;
				textureRect = spr.textureRect;
				int num2 = (int)((Rect)(ref textureRect)).height;
				textureRect = spr.textureRect;
				int num3 = (int)((Rect)(ref textureRect)).x;
				textureRect = spr.textureRect;
				Color[] pixels = val.GetPixels(num3, (int)((Rect)(ref textureRect)).y, num, num2);
				Object.Destroy((Object)(object)val);
				Texture2D val2 = new Texture2D(num, num2);
				val2.SetPixels(pixels);
				val2.Apply();
				return val2;
			}
			return spr.texture;
		}
	}
	/// <summary>
	/// Utility methods for working with text.
	/// </summary>
	public static class TextUtils
	{
		/// <summary>
		/// Convert PascalCase to Sentence case.
		/// </summary>
		public static string PascalCaseToSentenceCase(this string str)
		{
			if (str == null)
			{
				throw new ArgumentNullException("str");
			}
			return Regex.Replace(str, "[a-z][A-Z]", (Match m) => $"{m.Value[0]} {char.ToLower(m.Value[1])}");
		}
	}
	/// <summary>
	/// Gives access to the Windows open file dialog.
	/// http://www.pinvoke.net/default.aspx/comdlg32/GetOpenFileName.html
	/// http://www.pinvoke.net/default.aspx/Structures/OpenFileName.html
	/// http://www.pinvoke.net/default.aspx/Enums/OpenSaveFileDialgueFlags.html
	/// https://social.msdn.microsoft.com/Forums/en-US/2f4dd95e-5c7b-4f48-adfc-44956b350f38/getopenfilename-for-multiple-files?forum=csharpgeneral
	/// </summary>
	public class OpenFileDialog
	{
		private static class NativeMethods
		{
			[DllImport("comdlg32.dll", CharSet = CharSet.Unicode)]
			public static extern bool GetOpenFileName([In][Out] OpenFileName ofn);

			[DllImport("user32.dll")]
			public static extern IntPtr GetActiveWindow();
		}

		[Flags]
		public enum OpenSaveFileDialgueFlags
		{
			OFN_READONLY = 1,
			OFN_OVERWRITEPROMPT = 2,
			OFN_HIDEREADONLY = 4,
			OFN_NOCHANGEDIR = 8,
			OFN_SHOWHELP = 0x10,
			OFN_ENABLEHOOK = 0x20,
			OFN_ENABLETEMPLATE = 0x40,
			OFN_ENABLETEMPLATEHANDLE = 0x80,
			OFN_NOVALIDATE = 0x100,
			OFN_ALLOWMULTISELECT = 0x200,
			OFN_EXTENSIONDIFFERENT = 0x400,
			OFN_PATHMUSTEXIST = 0x800,
			OFN_FILEMUSTEXIST = 0x1000,
			OFN_CREATEPROMPT = 0x2000,
			OFN_SHAREAWARE = 0x4000,
			OFN_NOREADONLYRETURN = 0x8000,
			OFN_NOTESTFILECREATE = 0x10000,
			OFN_NONETWORKBUTTON = 0x20000,
			/// <summary>
			/// Force no long names for 4.x modules
			/// </summary>
			OFN_NOLONGNAMES = 0x40000,
			/// <summary>
			/// New look commdlg
			/// </summary>
			OFN_EXPLORER = 0x80000,
			OFN_NODEREFERENCELINKS = 0x100000,
			/// <summary>
			/// Force long names for 3.x modules
			/// </summary>
			OFN_LONGNAMES = 0x200000
		}

		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
		private class OpenFileName
		{
			public int structSize;

			public IntPtr dlgOwner = IntPtr.Zero;

			public IntPtr instance = IntPtr.Zero;

			public string filter;

			public string customFilter;

			public int maxCustFilter;

			public int filterIndex;

			public IntPtr file;

			public int maxFile;

			public string fileTitle;

			public int maxFileTitle;

			public string initialDir;

			public string title;

			public int flags;

			public short fileOffset;

			public short fileExtension;

			public string defExt;

			public IntPtr custData = IntPtr.Zero;

			public IntPtr hook = IntPtr.Zero;

			public string templateName;

			public IntPtr reservedPtr = IntPtr.Zero;

			public int reservedInt;

			public int flagsEx;
		}

		/// <summary>
		/// Arguments used for opening a single file
		/// </summary>
		public const OpenSaveFileDialgueFlags SingleFileFlags = OpenSaveFileDialgueFlags.OFN_NOCHANGEDIR | OpenSaveFileDialgueFlags.OFN_FILEMUSTEXIST | OpenSaveFileDialgueFlags.OFN_EXPLORER | OpenSaveFileDialgueFlags.OFN_LONGNAMES;

		/// <summary>
		/// Arguments used for opening multiple files
		/// </summary>
		public const OpenSaveFileDialgueFlags MultiFileFlags = OpenSaveFileDialgueFlags.OFN_NOCHANGEDIR | OpenSaveFileDialgueFlags.OFN_ALLOWMULTISELECT | OpenSaveFileDialgueFlags.OFN_FILEMUSTEXIST | OpenSaveFileDialgueFlags.OFN_EXPLORER | OpenSaveFileDialgueFlags.OFN_LONGNAMES;

		/// <summary>
		/// Dictionary storing last opened path per initialDir.
		/// Key is the initialDir, value is the last opened path.
		/// </summary>
		private static readonly Dictionary<string, string> LastOpenedPaths = new Dictionary<string, string>();

		private static readonly string lastOpenedPathsCachePath = Path.Combine(Paths.CachePath, "ModdingAPI.lastOpenedPaths");

		/// <inheritdoc cref="M:KKAPI.Utilities.OpenFileDialog.ShowDialog(System.String,System.String,System.String,System.String,KKAPI.Utilities.OpenFileDialog.OpenSaveFileDialgueFlags,System.String,System.IntPtr)" />
		[Obsolete("Use SystemFileDialog instead")]
		public static string[] ShowDialog(string title, string initialDir, string filter, string defaultExt, OpenSaveFileDialgueFlags flags, IntPtr owner = default(IntPtr))
		{
			return ShowDialog(title, initialDir, filter, defaultExt, flags, null, owner);
		}

		/// <summary>
		/// Show windows file open dialog. Blocks the thread until user closes the dialog. Returns list of selected files, or null if user cancelled the action.
		/// </summary>
		/// <param name="title">
		/// A string to be placed in the title bar of the dialog box. If this member is NULL, the system uses
		/// the default title (that is, Save As or Open)
		/// </param>
		/// <param name="initialDir">
		/// The initial directory. The algorithm for selecting the initial directory varies on different
		/// platforms.
		/// </param>
		/// <param name="filter">
		/// A list of filter pairs separated by |. First item is the display name, while the second is
		/// the actual filter (e.g. *.txt) Example: <code>"Log files (.log)|*.log|All files|*.*"</code>
		/// </param>
		/// <param name="defaultExt">
		/// The default extension. This extension is appended to the file name if the user fails to type
		/// an extension.
		/// </param>
		/// <param name="flags">
		/// A set of bit flags you can use to initialize the dialog box. When the dialog box returns, it sets these flags to
		/// indicate the user's input.
		/// This member can be a combination of the CommomDialgueFlags.
		/// </param>
		/// <param name="owner">Hwnd pointer of the owner window. IntPtr.Zero to use default parent</param>
		/// <param name="defaultFilename"> Filename that is initially entered in the filename box. </param>
		[Obsolete("Use SystemFileDialog instead")]
		public static string[] ShowDialog(string title, string initialDir, string filter, string defaultExt, OpenSaveFileDialgueFlags flags, string defaultFilename, IntPtr owner = default(IntPtr))
		{
			OpenFileName openFileName = new OpenFileName();
			openFileName.structSize = Marshal.SizeOf(openFileName);
			openFileName.filter = filter.Replace("|", "\0") + "\0";
			openFileName.fileTitle = new string(new char[2048]);
			openFileName.maxFileTitle = openFileName.fileTitle.Length;
			if (KoikatuAPI.RememberFilePickerFolder.Value != KoikatuAPI.RememberFilePickerFolderSetting.Disabled)
			{
				LastOpenedPaths.TryGetValue(initialDir, out openFileName.initialDir);
			}
			if (string.IsNullOrEmpty(openFileName.initialDir))
			{
				openFileName.initialDir = initialDir;
			}
			openFileName.title = title;
			openFileName.flags = (int)flags;
			if (defaultExt != null)
			{
				openFileName.defExt = defaultExt;
			}
			char[] array = new char[2048];
			defaultFilename?.CopyTo(0, array, 0, defaultFilename.Length);
			string text = new string(array);
			openFileName.file = Marshal.StringToBSTR(text);
			openFileName.maxFile = text.Length;
			if (owner == (IntPtr)0)
			{
				owner = NativeMethods.GetActiveWindow();
			}
			openFileName.dlgOwner = owner;
			bool runInBackground = Application.runInBackground;
			Application.runInBackground = false;
			string currentWorkingDirectory = Environment.CurrentDirectory;
			bool run = true;
			ThreadingHelper.Instance.StartAsyncInvoke((Func<Action>)delegate
			{
				while (run)
				{
					Environment.CurrentDirectory = currentWorkingDirectory;
				}
				return (Action)null;
			});
			bool openFileName2 = NativeMethods.GetOpenFileName(openFileName);
			run = false;
			Environment.CurrentDirectory = currentWorkingDirectory;
			Application.runInBackground = runInBackground;
			if (openFileName2)
			{
				List<string> list = new List<string>();
				long num = (long)openFileName.file;
				string text2 = Marshal.PtrToStringAuto(openFileName.file);
				while (!string.IsNullOrEmpty(text2))
				{
					list.Add(text2);
					num += text2.Length * 2 + 2;
					openFileName.file = (IntPtr)num;
					text2 = Marshal.PtrToStringAuto(openFileName.file);
				}
				LastOpenedPaths[initialDir] = Path.GetDirectoryName(list[0]);
				SaveFilePickerStates();
				if (list.Count == 1)
				{
					return list.ToArray();
				}
				string[] array2 = new string[list.Count - 1];
				for (int num2 = 0; num2 < array2.Length; num2++)
				{
					array2[num2] = list[0] + "\\" + list[num2 + 1];
				}
				return array2;
			}
			return null;
		}

		/// <summary>
		/// Show windows file open dialog. Doesn't pause the game.
		/// </summary>
		/// <param name="onAccept">Action that gets called with results of user's selection. Returns list of selected files, or null if user cancelled the action.
		/// WARNING: This runs on another thread! Game will crash if you attempt to access unity methods.
		/// You can use <code>KoikatuAPI.SynchronizedInvoke</code> to go back to the main thread.</param>
		/// <param name="title">
		/// A string to be placed in the title bar of the dialog box. If this member is NULL, the system uses
		/// the default title (that is, Save As or Open)
		/// </param>
		/// <param name="initialDir">
		/// The initial directory. The algorithm for selecting the initial directory varies on different
		/// platforms.
		/// </param>
		/// <param name="filter">
		/// A list of filter pairs separated by |. First item is the display name, while the second is
		/// the actual filter (e.g. *.txt) Example: <code>"Log files (.log)|*.log|All files|*.*"</code>
		/// </param>
		/// <param name="defaultExt">
		/// The default extension. This extension is appended to the file name if the user fails to type
		/// an extension.
		/// </param>
		/// <param name="flags">
		/// A set of bit flags you can use to initialize the dialog box. When the dialog box returns, it sets these flags to
		/// indicate the user's input.
		/// This member can be a combination of the CommomDialgueFlags.
		/// </param>
		public static void Show(Action<string[]> onAccept, string title, string initialDir, string filter, string defaultExt, OpenSaveFileDialgueFlags flags = OpenSaveFileDialgueFlags.OFN_NOCHANGEDIR | OpenSaveFileDialgueFlags.OFN_FILEMUSTEXIST | OpenSaveFileDialgueFlags.OFN_EXPLORER | OpenSaveFileDialgueFlags.OFN_LONGNAMES)
		{
			if (onAccept == null)
			{
				throw new ArgumentNullException("onAccept");
			}
			IntPtr handle = NativeMethods.GetActiveWindow();
			new Thread((ThreadStart)delegate
			{
				string[] obj = ShowDialog(title, initialDir, filter, defaultExt, flags, handle);
				onAccept(obj);
			}).Start();
		}

		internal static void SaveFilePickerStates()
		{
			try
			{
				using FileStream stream = File.Create(lastOpenedPathsCachePath);
				using StreamWriter streamWriter = new StreamWriter(stream);
				foreach (KeyValuePair<string, string> lastOpenedPath in LastOpenedPaths)
				{
					streamWriter.WriteLine(lastOpenedPath.Key + ", " + lastOpenedPath.Value);
				}
			}
			catch (Exception arg)
			{
				KoikatuAPI.Logger.LogError((object)$"Failed saving folder states to '{lastOpenedPathsCachePath}' because of error: {arg}");
			}
		}

		internal static void LoadFilePickerStates()
		{
			try
			{
				if (KoikatuAPI.RememberFilePickerFolder.Value != KoikatuAPI.RememberFilePickerFolderSetting.Enabled || !File.Exists(lastOpenedPathsCachePath))
				{
					return;
				}
				string[] array = File.ReadAllLines(lastOpenedPathsCachePath);
				string[] array2 = array;
				foreach (string text in array2)
				{
					if (!string.IsNullOrEmpty(text))
					{
						string[] array3 = text.Split(',');
						if (array3.Length == 2)
						{
							LastOpenedPaths[array3[0]] = array3[1];
						}
					}
				}
			}
			catch (Exception arg)
			{
				KoikatuAPI.Logger.LogError((object)$"Failed loading folder states from '{lastOpenedPathsCachePath}' because of error: {arg}");
			}
		}
	}
	/// <summary>
	/// Allows to move files to recycle bin instead of completely removing them.
	/// https://stackoverflow.com/questions/3282418/send-a-file-to-the-recycle-bin?answertab=votes#tab-top
	/// </summary>
	public static class RecycleBinUtil
	{
		/// <summary>
		/// Possible flags for the SHFileOperation method.
		/// </summary>
		[Flags]
		public enum FileOperationFlags : ushort
		{
			/// <summary>
			/// Do not show a dialog during the process
			/// </summary>
			FOF_SILENT = 4,
			/// <summary>
			/// Do not ask the user to confirm selection
			/// </summary>
			FOF_NOCONFIRMATION = 0x10,
			/// <summary>
			/// Delete the file to the recycle bin.  (Required flag to send a file to the bin
			/// </summary>
			FOF_ALLOWUNDO = 0x40,
			/// <summary>
			/// Do not show the names of the files or folders that are being recycled.
			/// </summary>
			FOF_SIMPLEPROGRESS = 0x100,
			/// <summary>
			/// Surpress errors, if any occur during the process.
			/// </summary>
			FOF_NOERRORUI = 0x400,
			/// <summary>
			/// Warn if files are too big to fit in the recycle bin and will need
			/// to be deleted completely.
			/// </summary>
			FOF_WANTNUKEWARNING = 0x4000
		}

		/// <summary>
		/// File Operation Function Type for SHFileOperation
		/// </summary>
		private enum FileOperationType : uint
		{
			/// <summary>
			/// Move the objects
			/// </summary>
			FO_MOVE = 1u,
			/// <summary>
			/// Copy the objects
			/// </summary>
			FO_COPY,
			/// <summary>
			/// Delete (or recycle) the objects
			/// </summary>
			FO_DELETE,
			/// <summary>
			/// Rename the object(s)
			/// </summary>
			FO_RENAME
		}

		/// <summary>
		/// SHFILEOPSTRUCT for SHFileOperation from COM
		/// </summary>
		[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
		private struct SHFILEOPSTRUCT
		{
			public readonly IntPtr hwnd;

			[MarshalAs(UnmanagedType.U4)]
			public FileOperationType wFunc;

			public string pFrom;

			public readonly string pTo;

			public FileOperationFlags fFlags;

			[MarshalAs(UnmanagedType.Bool)]
			public readonly bool fAnyOperationsAborted;

			public readonly IntPtr hNameMappings;

			public readonly string lpszProgressTitle;
		}

		/// <summary>
		/// Send file to recycle bin
		/// </summary>
		/// <param name="path">Location of directory or file to recycle</param>
		/// <param name="flags">FileOperationFlags to add in addition to FOF_ALLOWUNDO</param>
		public static bool MoveToRecycleBin(string path, FileOperationFlags flags)
		{
			try
			{
				SHFILEOPSTRUCT FileOp = new SHFILEOPSTRUCT
				{
					wFunc = FileOperationType.FO_DELETE,
					pFrom = path + "\0\0",
					fFlags = (FileOperationFlags.FOF_ALLOWUNDO | flags)
				};
				SHFileOperation(ref FileOp);
				return true;
			}
			catch (Exception)
			{
				return false;
			}
		}

		/// <summary>
		/// Send file silently to recycle bin.  Surpress dialog, surpress errors, delete if too large.
		/// </summary>
		/// <param name="path">Location of directory or file to recycle</param>
		public static bool MoveToRecycleBin(string path)
		{
			return MoveToRecycleBin(path, FileOperationFlags.FOF_SILENT | FileOperationFlags.FOF_NOCONFIRMATION | FileOperationFlags.FOF_NOERRORUI);
		}

		[DllImport("shell32.dll", CharSet = CharSet.Auto)]
		private static extern int SHFileOperation(ref SHFILEOPSTRUCT FileOp);
	}
	/// <summary>
	/// General utility extensions that don't fit in other categories.
	/// </summary>
	public static class Extensions
	{
		/// <summary>
		/// Wrap this dictionary in a read-only wrapper that will prevent any changes to it. 
		/// Warning: Any reference types inside the dictionary can still be modified.
		/// </summary>
		public static ReadOnlyDictionary<TKey, TValue> ToReadOnlyDictionary<TKey, TValue>(this IDictionary<TKey, TValue> original)
		{
			return new ReadOnlyDictionary<TKey, TValue>(original);
		}

		/// <summary>
		/// Mark GameObject of this Component as ignored by AutoTranslator. Prevents AutoTranslator from trying to translate custom UI elements.
		/// </summary>
		public static void MarkXuaIgnored(this Component target)
		{
			if ((Object)(object)target == (Object)null)
			{
				throw new ArgumentNullException("target");
			}
			GameObject gameObject = target.gameObject;
			((Object)gameObject).name = ((Object)gameObject).name + "(XUAIGNORE)";
		}

		/// <summary>
		/// Same as RemoveAllListeners but also disables all PersistentListeners.
		/// To avoid frustration always use this instead of RemoveAllListeners, unless you want to keep the PersistentListeners.
		/// </summary>
		public static void ActuallyRemoveAllListeners(this UnityEventBase evt)
		{
			evt.m_Calls.Clear();
			evt.m_Calls.ClearPersistent();
			evt.m_PersistentCalls.Clear();
			evt.m_CallsDirty = false;
		}

		/// <summary>
		/// Attempt to project each element of the sequence into a new form (Select but ignore exceptions).
		/// Exceptions thrown while doing this are ignored and any elements that fail to be converted are silently skipped.
		/// </summary>
		public static IEnumerable<T2> Attempt<T, T2>(this IEnumerable<T> items, Func<T, T2> action)
		{
			return items.Attempt(action, null);
		}

		/// <inheritdoc cref="M:KKAPI.Utilities.Extensions.Attempt``2(System.Collections.Generic.IEnumerable{``0},System.Func{``0,``1})" />
		public static IEnumerable<T2> Attempt<T, T2>(this IEnumerable<T> items, Func<T, T2> action, Action<Exception> onError)
		{
			foreach (T item in items)
			{
				T2 val;
				try
				{
					val = action(item);
				}
				catch (Exception obj)
				{
					onError?.Invoke(obj);
					continue;
				}
				yield return val;
			}
		}

		/// <summary>
		/// Destroy this GameObject. Safe to use on null objects.
		/// </summary>
		/// <param name="self">Object to destroy</param>
		/// <param name="useDestroyImmediate">Use DestroyImmediate instead of Destroy</param>
		/// <param name="detachParent">Set parent of the object to null before destroying it (useful when doing FindInChildren and such immediately after destroying to make sure that this destroyed object isn't included in the results)</param>
		public static void FancyDestroy(this GameObject self, bool useDestroyImmediate = false, bool detachParent = false)
		{
			if (!((Object)(object)self == (Object)null))
			{
				if (detachParent)
				{
					self.transform.SetParent((Transform)null);
				}
				if (useDestroyImmediate)
				{
					Object.DestroyImmediate((Object)(object)self);
				}
				else
				{
					Object.Destroy((Object)(object)self);
				}
			}
		}

		/// <summary>
		/// Get full GameObject "path" to this GameObject.
		/// Example: RootObject\ChildObject1\ChildObject2
		/// </summary>
		public static string GetFullPath(this GameObject self)
		{
			if ((Object)(object)self == (Object)null)
			{
				return string.Empty;
			}
			StringBuilder stringBuilder = new StringBuilder();
			bool flag = true;
			Transform val = self.transform;
			while ((Object)(object)val != (Object)null)
			{
				if (flag)
				{
					flag = false;
				}
				else
				{
					stringBuilder.Insert(0, "/");
				}
				stringBuilder.Insert(0, ((Object)((Component)val).gameObject).name);
				val = val.parent;
			}
			return stringBuilder.ToString();
		}

		/// <summary>
		/// Get full GameObject "path" to this Component.
		/// Example: RootObject\ChildObject1\ChildObject2 [Renderer]
		/// </summary>
		public static string GetFullPath(this Component self)
		{
			if ((Object)(object)self == (Object)null)
			{
				return string.Empty;
			}
			return self.gameObject.GetFullPath() + " [" + ((object)self).GetType().Name + "]";
		}

		/// <summary>
		/// Get the topmost parent of Transform that this this Component is attached to.
		/// </summary>
		public static Transform GetTopmostParent(this Component src)
		{
			return src.transform.GetTopmostParent();
		}

		/// <summary>
		/// Get the topmost parent of this GameObject.
		/// </summary>
		public static Transform GetTopmostParent(this GameObject src)
		{
			return src.transform.GetTopmostParent();
		}

		/// <summary>
		/// Get the topmost parent of this Transform.
		/// </summary>
		public static Transform GetTopmostParent(this Transform src)
		{
			while (Object.op_Implicit((Object)(object)src.parent))
			{
				src = src.parent;
			}
			return src;
		}

		/// <summary>
		/// Return true if the object is a "fake" null (i.e. it was destroyed).
		/// </summary>
		public static bool IsDestroyed(this Object obj)
		{
			if (obj != null)
			{
				return !Object.op_Implicit(obj);
			}
			return false;
		}

		public static AssignedAnotherWeights GetAaWeightsBody(this ChaControl ctrl)
		{
			return ctrl.aaWeightsBody;
		}

		/// <summary>
		/// Get value of a property through reflection
		/// </summary>
		/// <param name="self">Object that has the property</param>
		/// <param name="name">Name of the property</param>
		/// <param name="value">Value returned by the property</param>
		/// <returns>True if the property exists, flase if it doesn't</returns>
		public static bool GetPropertyValue(this object self, string name, out object value)
		{
			Traverse val = Traverse.Create(self).Property(name, (object[])null);
			if (val.PropertyExists())
			{
				value = val.GetValue();
				return true;
			}
			Debug.LogWarning((object)("Property " + name + " doesn't exist on " + self?.GetType().FullName));
			value = null;
			return false;
		}

		/// <summary>
		/// Set value of a property through reflection
		/// </summary>
		/// <param name="self">Object that has the property</param>
		/// <param name="name">Name of the property</param>
		/// <param name="value">Value to be set to the property</param>
		/// <returns>True if the property exists, flase if it doesn't</returns>
		public static bool SetPropertyValue(this object self, string name, object value)
		{
			return Traverse.Create(self).Property(name, (object[])null).SetValue(value)
				.PropertyExists();
		}

		/// <summary>
		/// Get value of a field through reflection
		/// </summary>
		/// <param name="self">Object that has the field</param>
		/// <param name="name">Name of the field</param>
		/// <param name="value">Value returned by the field</param>
		/// <returns>True if the field exists, flase if it doesn't</returns>
		public static bool GetFieldValue(this object self, string name, out object value)
		{
			Traverse val = Traverse.Create(self).Field(name);
			if (val.FieldExists())
			{
				value = val.GetValue();
				return true;
			}
			Debug.LogWarning((object)("Field " + name + " doesn't exist on " + self?.GetType().FullName));
			value = null;
			return false;
		}

		/// <summary>
		/// Set value of a field through reflection
		/// </summary>
		/// <param name="self">Object that has the field</param>
		/// <param name="name">Name of the property</param>
		/// <param name="value">Value to be set to the field</param>
		/// <returns>True if the field exists, flase if it doesn't</returns>
		public static bool SetFieldValue(this object self, string name, object value)
		{
			return Traverse.Create(self).Field(name).SetValue(value)
				.FieldExists();
		}

		internal static void SafeInvoke<T>(this T handler, Action<T> invokeCallback) where T : Delegate
		{
			if (handler == null)
			{
				return;
			}
			try
			{
				Delegate[] invocationList = handler.GetInvocationList();
				foreach (Delegate obj in invocationList)
				{
					try
					{
						invokeCallback((T)obj);
					}
					catch (Exception ex)
					{
						KoikatuAPI.Logger.LogError((object)("Event handler crashed with exception: " + ex));
					}
				}
			}
			catch (Exception ex2)
			{
				KoikatuAPI.Logger.LogError((object)("Unexpected crash when running events, some events might have been skipped! Reason: " + ex2));
			}
		}

		internal static void SafeInvokeWithLogging<T>(this T handler, Action<T> invokeCallback, string handlerName, ApiEventExecutionLogger eventLogger) where T : Delegate
		{
			if (handler == null)
			{
				return;
			}
			try
			{
				eventLogger?.EventHandlerBegin(handlerName);
				Delegate[] invocationList = handler.GetInvocationList();
				foreach (Delegate obj in invocationList)
				{
					eventLogger?.EventHandlerStart();
					try
					{
						invokeCallback((T)obj);
					}
					catch (Exception ex)
					{
						KoikatuAPI.Logger.LogError((object)("Event handler crashed with exception: " + ex));
					}
					eventLogger?.EventHandlerEnd(obj.Method);
				}
			}
			catch (Exception ex2)
			{
				KoikatuAPI.Logger.LogError((object)("Unexpected crash when running events, some events might have been skipped! Reason: " + ex2));
			}
		}

		/// <summary>
		/// This method compares two byte arrays for equality, returning true if they are identical and false otherwise.
		/// It is optimized for high performance and uses unsafe code.
		/// </summary>
		/// <param name="a">The first byte array to compare.</param>
		/// <param name="b">The second byte array to compare.</param>
		/// <returns>True if the byte arrays are equal, false otherwise.</returns>
		public unsafe static bool SequenceEqualFast(this byte[] a, byte[] b)
		{
			if (a == b)
			{
				return true;
			}
			if (a == null || b == null)
			{
				return false;
			}
			int num = a.Length;
			if (num != b.Length)
			{
				return false;
			}
			if (num <= 0)
			{
				return true;
			}
			fixed (byte* ptr = &a[0])
			{
				fixed (byte* ptr2 = &b[0])
				{
					int num2 = 0;
					if (((int)ptr & 7) == 0 && ((int)ptr2 & 7) == 0 && num >= 32)
					{
						num2 = num & -32;
						byte* ptr3 = ptr;
						byte* ptr4 = ptr2;
						byte* ptr5 = ptr + num2;
						while (*(long*)ptr3 == *(long*)ptr4)
						{
							ptr3 += 8;
							ptr4 += 8;
							if (*(long*)ptr3 != *(long*)ptr4)
							{
								break;
							}
							ptr3 += 8;
							ptr4 += 8;
							if (*(long*)ptr3 != *(long*)ptr4)
							{
								break;
							}
							ptr3 += 8;
							ptr4 += 8;
							if (*(long*)ptr3 != *(long*)ptr4)
							{
								break;
							}
							ptr3 += 8;
							ptr4 += 8;
							if (ptr3 != ptr5)
							{
								continue;
							}
							goto IL_015b;
						}
					}
					else
					{
						if (((int)ptr & 3) != 0 || ((int)ptr2 & 3) != 0 || num < 16)
						{
							goto IL_015b;
						}
						num2 = num & -16;
						byte* ptr6 = ptr;
						byte* ptr7 = ptr2;
						byte* ptr8 = ptr + num2;
						while (*(uint*)ptr6 == *(uint*)ptr7)
						{
							ptr6 += 4;
							ptr7 += 4;
							if (*(uint*)ptr6 != *(uint*)ptr7)
							{
								break;
							}
							ptr6 += 4;
							ptr7 += 4;
							if (*(uint*)ptr6 != *(uint*)ptr7)
							{
								break;
							}
							ptr6 += 4;
							ptr7 += 4;
							if (*(uint*)ptr6 != *(uint*)ptr7)
							{
								break;
							}
							ptr6 += 4;
							ptr7 += 4;
							if (ptr6 != ptr8)
							{
								continue;
							}
							goto IL_015b;
						}
					}
					goto end_IL_0038;
					IL_015b:
					int num3 = num2;
					while (num3 < num)
					{
						if (ptr[num3] == ptr2[num3])
						{
							num3++;
							continue;
						}
						goto end_IL_0038;
					}
					goto IL_0185;
					end_IL_0038:;
				}
			}
			return false;
			IL_0185:
			return true;
		}

		/// <summary>
		/// Check if the RectTransform's bounds are fully within the screen bounds.
		/// </summary>
		/// <param name="rectTransform">Transform to check</param>
		/// <param name="margin">How many pixels to keep away from screen edges. If negative will allow sticking past the screen edge by this many pixels.</param>
		public static bool IsInsideScreenBounds(this RectTransform rectTransform, int margin = 0)
		{
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_0029: Unknown result type (might be due to invalid IL or missing references)
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0036: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			//IL_004c: Unknown result type (might be due to invalid IL or missing references)
			Vector3[] array = (Vector3[])(object)new Vector3[4];
			rectTransform.GetWorldCorners(array);
			int num = Screen.width - margin;
			int num2 = Screen.height - margin;
			foreach (Vector3 val in array)
			{
				if (!(val.x >= (float)margin) || !(val.x <= (float)num) || !(val.y >= (float)margin) || !(val.y <= (float)num2))
				{
					return false;
				}
			}
			return true;
		}

		/// <summary>
		/// Get the screen-space rectangle of this RectTransform.
		/// </summary>
		public static Rect GetScreenRect(this RectTransform rectTransform)
		{
			//IL_0069: Unknown result type (might be due to invalid IL or missing references)
			Vector3[] array = (Vector3[])(object)new Vector3[4];
			rectTransform.GetWorldCorners(array);
			float x = array[0].x;
			float num = (float)Screen.height - array[1].y;
			float num2 = array[2].x - array[0].x;
			float num3 = array[1].y - array[0].y;
			return new Rect(x, num, num2, num3);
		}

		/// <summary>
		/// Return elements from a specified start position
		/// </summary>
		/// <param name="array">Array being operated on</param>
		/// <param name="start">First element to return</param>
		public static IEnumerable<T> Subset<T>(this T[] array, int start)
		{
			return array.Subset(start, array.Length - start);
		}

		/// <summary>
		/// Return a specific number of elements from a specified start position
		/// </summary>
		/// <param name="array">Array being operated on</param>
		/// <param name="start">First element to return</param>
		/// <param name="size">How many elements to return</param>
		public static IEnumerable<T> Subset<T>(this T[] array, int start, int size)
		{
			if (start < 0)
			{
				throw new ArgumentOutOfRangeException("start", "Start should be positive!");
			}
			if (start >= array.Length)
			{
				throw new ArgumentOutOfRangeException("start", "Start is outside of array bounds!");
			}
			if (size < 1)
			{
				throw new ArgumentOutOfRangeException("size", "Size should be positive!");
			}
			if (start + size > array.Length)
			{
				throw new ArgumentOutOfRangeException("size", "Start + size goes beyond array bounds!");
			}
			for (int i = start; i < start + size; i++)
			{
				yield return array[i];
			}
		}
	}
	/// <summary>
	/// Class that abstracts away AutoTranslator. It lets you translate text to current language.
	/// </summary>
	public static class TranslationHelper
	{
		private static readonly Action<string, Action<string>> _translatorCallback;

		private static readonly Func<string, string> _tryTranslateCallback;

		/// <summary>
		/// True if a reasonably recent version of AutoTranslator is installed.
		/// It might return false for some very old versions that don't have the necessary APIs to make this class work.
		/// </summary>
		public static bool AutoTranslatorInstalled { get; }

		static TranslationHelper()
		{
			Type type = Type.GetType("XUnity.AutoTranslator.Plugin.Core.ITranslator, XUnity.AutoTranslator.Plugin.Core", throwOnError: false);
			if (type != null && type.GetMethods().Any((MethodInfo x) => x.Name == "TranslateAsync"))
			{
				_translatorCallback = delegate(string s, Action<string> action)
				{
					AutoTranslator.Default.TranslateAsync(s, (Action<TranslationResult>)delegate(TranslationResult result)
					{
						if (result.Succeeded)
						{
							action(result.TranslatedText);
						}
					});
				};
				_tryTranslateCallback = (string s) => (!AutoTranslator.Default.TryTranslate(s, ref s)) ? null : s;
				AutoTranslatorInstalled = true;
			}
			else
			{
				KoikatuAPI.Logger.LogWarning((object)"Could not find method AutoTranslator.Default.TranslateAsync, translations will be limited or unavailable");
				_translatorCallback = null;
			}
		}

		/// <summary>
		/// Queries AutoTranslator to provide a translated text for the untranslated text.
		/// If the translation cannot be found in the cache, it will make a request to the translator selected by the user.
		/// If AutoTranslator is not installed, this will do nothing.
		/// </summary>
		/// <param name="untranslatedText">The untranslated text to provide a translation for.</param>
		/// <param name="onCompleted">Callback with the completed translation. It can return immediately or at some later point.</param>
		public static void TranslateAsync(string untranslatedText, Action<string> onCompleted)
		{
			if (onCompleted == null)
			{
				throw new ArgumentNullException("onCompleted");
			}
			if (!string.IsNullOrEmpty(untranslatedText))
			{
				_translatorCallback?.Invoke(untranslatedText, onCompleted);
			}
		}

		/// <summary>
		/// Queries the plugin to provide a translated text for the untranslated text.
		/// If the translation cannot be found in the cache, the method returns false
		/// and returns null as the untranslated text.
		/// </summary>
		/// <param name="untranslatedText">The untranslated text to provide a translation for.</param>
		/// <param name="translatedText">The translated text.</param>
		public static bool TryTranslate(string untranslatedText, out string translatedText)
		{
			if (string.IsNullOrEmpty(untranslatedText) || _tryTranslateCallback == null)
			{
				translatedText = null;
				return false;
			}
			translatedText = _tryTranslateCallback(untranslatedText);
			return translatedText != null;
		}
	}
	/// <summary>
	/// String comparer that is equivalent to the one used by Windows Explorer to sort files (e.g. 2 will go before 10, unlike normal compare).
	/// </summary>
	/// <inheritdoc />
	public class WindowsStringComparer : IComparer<string>
	{
		[DllImport("shlwapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
		private static extern int StrCmpLogicalW(string x, string y);

		/// <summary>
		/// Compare two strings with rules used by Windows Explorer to logically sort files.
		/// </summary>
		public int Compare(string x, string y)
		{
			return StrCmpLogicalW(x, y);
		}

		/// <summary>
		/// Compare two strings with rules used by Windows Explorer to logically sort files.
		/// </summary>
		public static int LogicalCompare(string x, string y)
		{
			return StrCmpLogicalW(x, y);
		}
	}
}
namespace KKAPI.Chara
{
	/// <summary>
	/// Provides an easy way to add custom logic to all characters in the game and in studio. 
	/// It takes care of all the error-prone plumbing and lets you easily save and load data to the character cards.
	/// </summary>
	public static class CharacterApi
	{
		/// <summary>
		/// Information about a single kind of a <see cref="T:KKAPI.Chara.CharaCustomFunctionController" />. New kind is created every time
		/// you call <see cref="M:KKAPI.Chara.CharacterApi.RegisterExtraBehaviour``1(System.String)" />.
		/// </summary>
		public sealed class ControllerRegistration
		{
			private readonly List<CharaCustomFunctionController> _instances = new List<CharaCustomFunctionController>();

			/// <summary>
			/// All currently existing instances of this kind of controller.
			/// </summary>
			public IEnumerable<CharaCustomFunctionController> Instances => _instances.Where((CharaCustomFunctionController x) => (Object)(object)x != (Object)null);

			/// <summary>
			/// Type of the custom controller kind.
			/// </summary>
			public Type ControllerType { get; }

			/// <summary>
			/// ID of the extended data used by this controller kind.
			/// </summary>
			public string ExtendedDataId { get; }

			/// <summary>
			/// Method used to copy extended data used by this controller in case that's necessary.
			/// </summary>
			public CopyExtendedDataFunc ExtendedDataCopier { get; }

			/// <summary>
			/// If true, the current state of all controllers of this kind should be preserved inside <see cref="M:KKAPI.Chara.CharaCustomFunctionController.OnReload(KKAPI.GameMode,System.Boolean)" />.
			/// New extended data will not be read, instead currently data will be reused, or the reload will not happen at all.
			/// </summary>
			public bool MaintainState { get; set; }

			/// <summary>
			/// If true, the current state of all controllers of this kind should be preserved inside <see cref="M:KKAPI.Chara.CharaCustomFunctionController.OnCoordinateBeingLoaded(ChaFileCoordinate,System.Boolean)" />.
			/// New extended data will not be read, instead currently data will be reused, or the load will not happen at all.
			/// </summary>
			public bool MaintainCoordinateState { get; set; }

			internal ControllerRegistration(Type controllerType, string extendedDataId, CopyExtendedDataFunc extendedDataCopier)
			{
				ControllerType = controllerType;
				ExtendedDataId = extendedDataId;
				ExtendedDataCopier = extendedDataCopier;
			}

			internal void CreateInstance(ChaControl target)
			{
				CharaCustomFunctionController charaCustomFunctionController = (CharaCustomFunctionController)(object)((Component)target).gameObject.AddComponent(ControllerType);
				charaCustomFunctionController.ControllerRegistration = this;
				_instances.Add(charaCustomFunctionController);
				_instances.RemoveAll((CharaCustomFunctionController x) => (Object)(object)x == (Object)null);
			}
		}

		/// <summary>
		/// Override to supply custom extended data copying logic.
		/// By default copies all data under <code>ExtendedDataId</code> by reference.
		/// </summary>
		/// <param name="dst">Copy current character's ext data to this character</param>
		/// <param name="src">Current character to copy the data from</param>
		public delegate void CopyExtendedDataFunc(ChaFile dst, ChaFile src);

		internal static class Hooks
		{
			/// <summary>
			/// Prevents firing coordinate load events when the coordinate window is populating
			/// </summary>
			public static bool ClothesFileControlLoading;

			private static readonly HashSet<CharaData> _dirtyCharas = new HashSet<CharaData>();

			public static void InitHooks()
			{
				//IL_0058: Unknown result type (might be due to invalid IL or missing references)
				//IL_0065: Expected O, but got Unknown
				//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
				//IL_00ba: Expected O, but got Unknown
				//IL_0102: Unknown result type (might be due to invalid IL or missing references)
				//IL_010f: Expected O, but got Unknown
				//IL_0159: Unknown result type (might be due to invalid IL or missing references)
				//IL_0166: Expected O, but got Unknown
				//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
				//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
				//IL_01c0: Expected O, but got Unknown
				Harmony val = Harmony.CreateAndPatchAll(typeof(Hooks), (string)null);
				MethodInfo methodInfo = typeof(ChaControl).GetMethods().Single((MethodInfo info) => info.Name == "Initialize" && info.GetParameters().Length >= 5);
				val.Patch((MethodBase)methodInfo, (HarmonyMethod)null, new HarmonyMethod(typeof(Hooks), "ChaControl_InitializePostHook", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				MethodInfo methodInfo2 = typeof(ChaControl).GetMethods().Single((MethodInfo info) => info.Name == "ReloadAsync" && info.GetParameters().Length >= 5);
				val.Patch((MethodBase)methodInfo2, (HarmonyMethod)null, new HarmonyMethod(typeof(Hooks), "ReloadAsyncPostHook", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				MethodInfo methodInfo3 = typeof(ChaControl).GetMethods().Single((MethodInfo info) => info.Name == "ReloadNoAsync" && info.GetParameters().Length >= 4);
				val.Patch((MethodBase)methodInfo3, (HarmonyMethod)null, new HarmonyMethod(typeof(Hooks), "ReloadNoAsyncPostHook", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				MethodInfo methodInfo4 = typeof(ChaFile).GetMethods().Single((MethodInfo info) => info.Name == "CopyAll");
				val.Patch((MethodBase)methodInfo4, (HarmonyMethod)null, new HarmonyMethod(typeof(Hooks), "ChaFile_CopyChaFileHook", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				val.Patch((MethodBase)AccessTools.FirstMethod(typeof(ChaFile), (Func<MethodInfo, bool>)((MethodInfo info) => info.Name == "LoadFile" && info.GetParameters().FirstOrDefault()?.ParameterType == typeof(BinaryReader))), new HarmonyMethod(typeof(Hooks), "ChaFileLoadHook", (Type[])null)
				{
					wrapTryCatch = true
				}, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			}

			private static void ChaFileLoadHook(ChaFile __instance, BinaryReader br)
			{
				if (br.BaseStream is FileStream fileStream)
				{
					string fullPath = Path.GetFullPath(fileStream.Name);
					CharacterExtensions.ChaFileFullPathLookup[__instance] = fullPath;
				}
			}

			public static void ChaControl_InitializePostHook(ChaControl __instance)
			{
				KoikatuAPI.Logger.LogDebug((object)("Character card load: " + GetLogName((ChaFile)(object)((__instance != null) ? ((ChaInfo)__instance).chaFile : null)) + " " + (MakerAPI.CharaListIsLoading ? "inside CharaList" : string.Empty)));
				ChaControls.Add(__instance);
				if (!MakerAPI.CharaListIsLoading)
				{
					CreateOrAddBehaviours(__instance);
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(ChaControl), "OnDestroy")]
			public static void ChaControl_OnDestroyHook(ChaControl __instance)
			{
				ChaControls.Remove(__instance);
			}

			/// <summary>
			/// Needed for saving in class maker, rest is handled by ExtendedSave.CardBeingSaved
			/// </summary>
			[HarmonyPrefix]
			[HarmonyPatch(typeof(CvsExit), "ExitSceneRestoreStatus", new Type[] { typeof(string) })]
			public static void CvsExit_ExitSceneRestoreStatus(string strInput, CvsExit __instance)
			{
				OnCardBeingSaved((ChaFile)(object)((ChaInfo)Singleton<CustomBase>.Instance.chaCtrl).chaFile);
			}

			public static void ChaFile_CopyChaFileHook(ChaFile __instance, ChaFile _chafile)
			{
				OnCopyChaFile(__instance, _chafile);
			}

			private static void OnCopyChaFile(ChaFile destination, ChaFile source)
			{
				foreach (KeyValuePair<int, ControllerRegistration> registeredHandler in _registeredHandlers)
				{
					if (registeredHandler.Value.ExtendedDataCopier != null)
					{
						try
						{
							registeredHandler.Value.ExtendedDataCopier(destination, source);
						}
						catch (Exception ex)
						{
							KoikatuAPI.Logger.LogError((object)ex);
						}
					}
				}
			}

			/// <summary>
			/// Fix extended data being lost in ADV by copying it over when chara data is copied
			/// </summary>
			public static IEnumerable<CodeInstruction> FixEventSceneLambdaTpl(MethodBase original, IEnumerable<CodeInstruction> instructions)
			{
				//IL_006c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0072: Expected O, but got Unknown
				//IL_0092: Unknown result type (might be due to invalid IL or missing references)
				//IL_0098: Expected O, but got Unknown
				//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
				//IL_00a6: Expected O, but got Unknown
				//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
				//IL_00c9: Expected O, but got Unknown
				List<CodeInstruction> list = instructions.ToList();
				FieldInfo target = AccessTools.Field(typeof(ChaFile), "pngData");
				if (target == null)
				{
					throw new ArgumentNullException("target");
				}
				int num = list.FindIndex((CodeInstruction instruction) => instruction.opcode == OpCodes.Stfld && instruction.operand is FieldInfo fieldInfo && fieldInfo == target);
				if (num > 0)
				{
					list.InsertRange(num + 1, (IEnumerable<CodeInstruction>)(object)new CodeInstruction[4]
					{
						new CodeInstruction(OpCodes.Ldloc_2, (object)null),
						new CodeInstruction(OpCodes.Callvirt, (object)AccessTools.Property(typeof(CharaData), "charFile").GetGetMethod()),
						new CodeInstruction(OpCodes.Ldloc_1, (object)null),
						new CodeInstruction(OpCodes.Call, (object)AccessTools.Method(typeof(Hooks), "OnCopyChaFile", (Type[])null, (Type[])null))
					});
					if (KoikatuAPI.EnableDebugLogging)
					{
						KoikatuAPI.Logger.LogDebug((object)("FixEventSceneLambdaTpl success on " + GeneralExtensions.FullDescription(original)));
					}
				}
				return list;
			}

			/// <summary>
			/// Needed to update controllers after ADV scene finishes loading since characters get loaded async so other events fire too early
			/// </summary>
			[HarmonyPostfix]
			[HarmonyPatch(typeof(CharaData), "Initialize")]
			public static void CharaData_InitializePost(CharaData __instance)
			{
				if (__instance.isADVCreateChara)
				{
					ReloadChara(__instance.chaCtrl);
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(LiveCharaSelectSprite), "Start")]
			public static void LiveCharaSelectSprite_StartPostHook(LiveCharaSelectSprite __instance)
			{
				//IL_0029: Unknown result type (might be due to invalid IL or missing references)
				//IL_0033: Expected O, but got Unknown
				Button btnIdolBack = __instance.btnIdolBack;
				if (btnIdolBack != null)
				{
					((UnityEvent)btnIdolBack.onClick).AddListener((UnityAction)delegate
					{
						((MonoBehaviour)__instance).StartCoroutine(DelayedReloadChara(((CharaData)__instance.heroine).chaCtrl));
					});
				}
			}

			/// <summary>
			/// Force reload when going to next day in school
			/// It's needed because after 1st day since loading the characters are reset but not reloaded, and can cause issues
			/// </summary>
			[HarmonyPrefix]
			[HarmonyPatch(typeof(ActionScene), "NPCLoadAll", new Type[] { })]
			[HarmonyPatch(typeof(ActionScene), "NPCLoadAll", new Type[] { typeof(bool) })]
			public static void ActionScene_NPCLoadAllPreHook()
			{
				CollectionExtensions.Do<Heroine>(Game.HeroineList.Where((Heroine x) => (Object)(object)((x != null) ? ((CharaData)x).chaCtrl : null) != (Object)null), (Action<Heroine>)delegate(Heroine x)
				{
					OnCardBeingSaved(((CharaData)x).chaCtrl, GameMode.MainGame);
				});
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(ActionScene), "NPCLoadAll", new Type[] { })]
			[HarmonyPatch(typeof(ActionScene), "NPCLoadAll", new Type[] { typeof(bool) })]
			public static void ActionScene_NPCLoadAllPostHook(ActionScene __instance, UniTask __result)
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				((MonoBehaviour)__instance).StartCoroutine(__result.WaitForFinishCo().AppendCo(new Action[1]
				{
					delegate
					{
						CollectionExtensions.Do<Heroine>(Game.HeroineList.Where((Heroine x) => Object.op_Implicit((Object)(object)((x != null) ? ((CharaData)x).chaCtrl : null))), (Action<Heroine>)delegate(Heroine x)
						{
							ReloadChara(((CharaData)x).chaCtrl);
						});
					}
				}));
			}

			public static void ReloadAsyncPostHook(bool noChangeClothes, bool noChangeHead, bool noChangeHair, bool noChangeBody, ChaControl __instance, ref IEnumerator __result)
			{
				if (!(noChangeClothes || noChangeHead || noChangeHair || noChangeBody) && !IsCurrentlyReloading(__instance))
				{
					IEnumerator enumerator = __result;
					__result = new IEnumerator[2]
					{
						enumerator,
						DelayedReloadChara(__instance)
					}.GetEnumerator();
				}
			}

			public static void ReloadNoAsyncPostHook(bool noChangeClothes, bool noChangeHead, bool noChangeHair, bool noChangeBody, ChaControl __instance)
			{
				if (!(noChangeClothes || noChangeHead || noChangeHair || noChangeBody) && !MakerAPI.InsideMaker)
				{
					ReloadChara(__instance);
				}
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(clothesFileControl), "Initialize")]
			public static void clothesFileControl_InitializePreHook()
			{
				ClothesFileControlLoading = true;
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(clothesFileControl), "Initialize")]
			public static void clothesFileControl_InitializePostHook()
			{
				ClothesFileControlLoading = false;
			}

			/// <summary>
			/// Mark character to reload next time their assigned ChaControl changes, so that any changes in function 
			/// controller on previous chara can get propagated to controller on new chara
			/// todo limit this better to avoid unnecessary reloads? might not be an issue
			/// </summary>
			internal static bool SetDirty(CharaData chara, bool dirty)
			{
				if (dirty && GameAPI.GameBeingSaved)
				{
					return false;
				}
				if (!dirty)
				{
					return _dirtyCharas.Remove(chara);
				}
				return _dirtyCharas.Add(chara);
			}

			[HarmonyPrefix]
			[HarmonyPatch(/*Could not decode attribute arguments.*/)]
			private static void OnChaCtrlChangePre(ChaControl value, CharaData __instance, out bool __state)
			{
				__state = (Object)(object)value != (Object)(object)__instance.chaCtrl;
			}

			[HarmonyFinalizer]
			[HarmonyPatch(/*Could not decode attribute arguments.*/)]
			private static void OnChaCtrlChangePre(ChaControl value, CharaData __instance, bool __state)
			{
				if (__state && _dirtyCharas.Remove(__instance))
				{
					ReloadChara(value);
				}
			}
		}

		[Serializable]
		[CompilerGenerated]
		private sealed class <>c
		{
			public static readonly <>c <>9 = new <>c();

			public static Func<KeyValuePair<int, ControllerRegistration>, IEnumerable<CharaCustomFunctionController>> <>9__7_0;

			public static EventHandler<ChaFileLoadedEventArgs> <>9__15_0;

			public static CoordinateEventHandler <>9__15_1;

			public static CoordinateEventHandler <>9__15_2;

			public static Action <>9__16_1;

			internal IEnumerable<CharaCustomFunctionController> <GetBehaviours>b__7_0(KeyValuePair<int, ControllerRegistration> x)
			{
				return x.Value.Instances;
			}

			internal void <Init>b__15_0(object sender, ChaFileLoadedEventArgs args)
			{
				ChaControl characterControl = MakerAPI.GetCharacterControl();
				if ((Object)(object)characterControl != (Object)null)
				{
					ReloadChara(characterControl);
				}
			}

			internal void <Init>b__15_1(ChaFileCoordinate file)
			{
				if (file != null)
				{
					ChaControl characterControl = MakerAPI.GetCharacterControl();
					if ((Object)(object)characterControl == (Object)null)
					{
						KoikatuAPI.Logger.LogError((object)("OnCoordinateBeingSaved fired outside chara maker for " + file.coordinateName));
						KoikatuAPI.Logger.LogInfo((object)new StackTrace());
					}
					else
					{
						OnCoordinateBeingSaved(characterControl, file);
					}
				}
			}

			internal void <Init>b__15_2(ChaFileCoordinate file)
			{
				if (!Hooks.ClothesFileControlLoading && file != null)
				{
					ChaControl val = ChaControls.FirstOrDefault((ChaControl x) => x.nowCoordinate == file);
					if ((Object)(object)val != (Object)null)
					{
						OnCoordinateBeingLoaded(val, file);
					}
				}
			}

			internal void <CreateOrAddBehaviours>b__16_1()
			{
			}
		}

		internal static readonly HashSet<ChaControl> ChaControls = new HashSet<ChaControl>();

		private static readonly SortedList<int, ControllerRegistration> _registeredHandlers = new SortedList<int, ControllerRegistration>();

		private static readonly HashSet<ChaControl> _currentlyReloading = new HashSet<ChaControl>();

		/// <summary>
		/// All currently registered kinds of <see cref="T:KKAPI.Chara.CharaCustomFunctionController" /> controllers.
		/// </summary>
		public static IEnumerable<ControllerRegistration> RegisteredHandlers => _registeredHandlers.Values;

		/// <summary>
		/// Fired after all CharaCustomFunctionController have updated.
		/// </summary>
		public static event EventHandler<CharaReloadEventArgs> CharacterReloaded;

		/// <summary>
		/// Fired after a coordinate card was loaded and all controllers were updated.
		/// Not filed if the coordinate file was not loaded into a character (so not during list updates). 
		/// </summary>
		public static event EventHandler<CoordinateEventArgs> CoordinateLoaded;

		/// <summary>
		/// Fired just before a coordinate card is saved, but after all controllers wrote their data.
		/// </summary>
		public static event EventHandler<CoordinateEventArgs> CoordinateSaving;

		public static ChaControl FileControlToChaControl(ChaFileControl fileControl)
		{
			return ChaControls.Single((ChaControl x) => ((ChaInfo)x).chaFile == fileControl);
		}

		public static IEnumerable<CharaCustomFunctionController> GetBehaviours(ChaControl character = null)
		{
			if ((Object)(object)character == (Object)null)
			{
				return _registeredHandlers.SelectMany((KeyValuePair<int, ControllerRegistration> x) => x.Value.Instances);
			}
			return ((Component)character).GetComponents<CharaCustomFunctionController>();
		}

		/// <summary>
		/// Get the first controller that was registered with the specified extendedDataId.
		/// </summary>
		public static ControllerRegistration GetRegisteredBehaviour(string extendedDataId)
		{
			return _registeredHandlers.Values.First((ControllerRegistration registration) => string.Equals(registration.ExtendedDataId, extendedDataId, StringComparison.Ordinal));
		}

		/// <summary>
		/// Get the first controller of the specified type that was registered. The type has to be an exact match.
		/// </summary>
		public static ControllerRegistration GetRegisteredBehaviour(Type controllerType)
		{
			return _registeredHandlers.Values.First((ControllerRegistration registration) => registration.ControllerType == controllerType);
		}

		/// <summary>
		/// Get the first controller of the specified type that was registered with the specified extendedDataId. The type has to be an exact match.
		/// </summary>
		public static ControllerRegistration GetRegisteredBehaviour(Type controllerType, string extendedDataId)
		{
			return _registeredHandlers.Values.First((ControllerRegistration registration) => registration.ControllerType == controllerType && string.Equals(registration.ExtendedDataId, extendedDataId, StringComparison.Ordinal));
		}

		/// <summary>
		/// Register new functionality that will be automatically added to all characters (where applicable).
		/// Offers easy API for saving and loading extended data, and for running logic to apply it to the characters.
		/// All necessary hooking and event subscribing is done for you. All you have to do is create a type
		/// that inherits from <code>CharaExtraBehaviour</code> (don't make instances, the API will make them for you).
		/// </summary>
		/// <typeparam name="T">Type with your custom logic to add to a character</typeparam>
		/// <param name="extendedDataId">Extended data ID used by this behaviour. Set to null if not used. Needed to copy the data in some situations.</param>
		public static void RegisterExtraBehaviour<T>(string extendedDataId) where T : CharaCustomFunctionController, new()
		{
			RegisterExtraBehaviour<T>(extendedDataId, 1000);
		}

		/// <summary>
		/// Register new functionality that will be automatically added to all characters (where applicable).
		/// Offers easy API for saving and loading extended data, and for running logic to apply it to the characters.
		/// All necessary hooking and event subscribing is done for you. All you have to do is create a type
		/// that inherits from <code>CharaExtraBehaviour</code> (don't make instances, the API will make them for you).
		/// </summary>
		/// <typeparam name="T">Type with your custom logic to add to a character</typeparam>
		/// <param name="extendedDataId">Extended data ID used by this behaviour. Set to null if not used. Needed to copy the data in some situations.</param>
		/// <param name="priority">Default value is 1000, Decrease to increase priority or vice versa such on <see cref="M:KKAPI.Chara.CharaCustomFunctionController.OnReload(KKAPI.GameMode)" /> or related functions.</param>
		public static void RegisterExtraBehaviour<T>(string extendedDataId, int priority) where T : CharaCustomFunctionController, new()
		{
			CopyExtendedDataFunc customDataCopier = ((extendedDataId == null) ? null : new CopyExtendedDataFunc(BasicCopier));
			RegisterExtraBehaviour<T>(extendedDataId, customDataCopier, priority);
			void BasicCopier(ChaFile dst, ChaFile src)
			{
				PluginData extendedDataById = ExtendedSave.GetExtendedDataById(src, extendedDataId);
				ExtendedSave.SetExtendedDataById(dst, extendedDataId, extendedDataById);
			}
		}

		/// <summary>
		/// Register new functionality that will be automatically added to all characters (where applicable).
		/// Offers easy API for saving and loading extended data, and for running logic to apply it to the characters.
		/// All necessary hooking and event subscribing is done for you. All you have to do is create a type
		/// that inherits from <code>CharaExtraBehaviour</code> (don't make instances, the API will make them for you).
		/// </summary>
		/// <typeparam name="T">Type with your custom logic to add to a character</typeparam>
		/// <param name="extendedDataId">Extended data ID used by this behaviour. Set to null if not used.</param>
		/// <param name="customDataCopier">Override default extended data copy logic</param>
		public static void RegisterExtraBehaviour<T>(string extendedDataId, CopyExtendedDataFunc customDataCopier) where T : CharaCustomFunctionController, new()
		{
			RegisterExtraBehaviour<T>(extendedDataId, customDataCopier, 1000);
		}

		/// <summary>
		/// Register new functionality that will be automatically added to all characters (where applicable).
		/// Offers easy API for saving and loading extended data, and for running logic to apply it to the characters.
		/// All necessary hooking and event subscribing is done for you. All you have to do is create a type
		/// that inherits from <code>CharaExtraBehaviour</code> (don't make instances, the API will make them for you).
		/// </summary>
		/// <typeparam name="T">Type with your custom logic to add to a character</typeparam>
		/// <param name="extendedDataId">Extended data ID used by this behaviour. Set to null if not used.</param>
		/// <param name="customDataCopier">Override default extended data copy logic</param>
		/// <param name="priority">Default value is 1000, Decrease to increase priority or vice versa such on <see cref="M:KKAPI.Chara.CharaCustomFunctionController.OnReload(KKAPI.GameMode)" /> or related functions.</param>
		public static void RegisterExtraBehaviour<T>(string extendedDataId, CopyExtendedDataFunc customDataCopier, int priority) where T : CharaCustomFunctionController, new()
		{
			while (_registeredHandlers.ContainsKey(priority))
			{
				priority++;
			}
			_registeredHandlers.Add(priority, new ControllerRegistration(typeof(T), extendedDataId, customDataCopier));
		}

		internal static void Init()
		{
			//IL_000c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Expected O, but got Unknown
			//IL_004e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0053: Unknown result type (might be due to invalid IL or missing references)
			//IL_0059: Expected O, but got Unknown
			//IL_0072: Unknown result type (might be due to invalid IL or missing references)
			//IL_0077: Unknown result type (might be due to invalid IL or missing references)
			//IL_007d: Expected O, but got Unknown
			Hooks.InitHooks();
			ExtendedSave.CardBeingSaved += new CardEventHandler(OnCardBeingSaved);
			MakerAPI.ChaFileLoaded += delegate
			{
				ChaControl characterControl = MakerAPI.GetCharacterControl();
				if ((Object)(object)characterControl != (Object)null)
				{
					ReloadChara(characterControl);
				}
			};
			object obj = <>c.<>9__15_1;
			if (obj == null)
			{
				CoordinateEventHandler val = delegate(ChaFileCoordinate file)
				{
					if (file != null)
					{
						ChaControl characterControl = MakerAPI.GetCharacterControl();
						if ((Object)(object)characterControl == (Object)null)
						{
							KoikatuAPI.Logger.LogError((object)("OnCoordinateBeingSaved fired outside chara maker for " + file.coordinateName));
							KoikatuAPI.Logger.LogInfo((object)new StackTrace());
						}
						else
						{
							OnCoordinateBeingSaved(characterControl, file);
						}
					}
				};
				<>c.<>9__15_1 = val;
				obj = (object)val;
			}
			ExtendedSave.CoordinateBeingSaved += (CoordinateEventHandler)obj;
			object obj2 = <>c.<>9__15_2;
			if (obj2 == null)
			{
				CoordinateEventHandler val2 = delegate(ChaFileCoordinate file)
				{
					if (!Hooks.ClothesFileControlLoading && file != null)
					{
						ChaControl val3 = ChaControls.FirstOrDefault((ChaControl x) => x.nowCoordinate == file);
						if ((Object)(object)val3 != (Object)null)
						{
							OnCoordinateBeingLoaded(val3, file);
						}
					}
				};
				<>c.<>9__15_2 = val2;
				obj2 = (object)val2;
			}
			ExtendedSave.CoordinateBeingLoaded += (CoordinateEventHandler)obj2;
			if (KoikatuAPI.EnableDebugLogging)
			{
				RegisterExtraBehaviour<TestCharaCustomFunctionController>("TestCharaCustomFunctionController");
			}
		}

		private static void CreateOrAddBehaviours(ChaControl target)
		{
			//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
			//IL_0127: Expected O, but got Unknown
			foreach (KeyValuePair<int, ControllerRegistration> handler in _registeredHandlers)
			{
				CharaCustomFunctionController charaCustomFunctionController = ((Component)target).gameObject.GetComponents(handler.Value.ControllerType).Cast<CharaCustomFunctionController>().FirstOrDefault((CharaCustomFunctionController x) => x.ExtendedDataId == handler.Value.ExtendedDataId);
				if ((Object)(object)charaCustomFunctionController == (Object)null)
				{
					try
					{
						handler.Value.CreateInstance(target);
					}
					catch (Exception ex)
					{
						KoikatuAPI.Logger.LogError((object)ex);
					}
				}
			}
			CharaCustomFunctionController[] controllers = ((Component)target).GetComponents<CharaCustomFunctionController>();
			ObservableExtensions.Subscribe<Unit>(ObservableTriggerExtensions.UpdateAsObservable((Component)(object)target), (Action<Unit>)delegate
			{
				//IL_0012: Unknown result type (might be due to invalid IL or missing references)
				//IL_0028: Unknown result type (might be due to invalid IL or missing references)
				//IL_002a: Unknown result type (might be due to invalid IL or missing references)
				//IL_006e: Unknown result type (might be due to invalid IL or missing references)
				//IL_005a: Unknown result type (might be due to invalid IL or missing references)
				bool flag = false;
				CoordinateType val = (CoordinateType)((ChaInfo)target).fileStatus.coordinateType;
				for (int i = 0; i < controllers.Length; i++)
				{
					BehaviorSubject<CoordinateType> currentCoordinate = controllers[i].CurrentCoordinate;
					if (i == 0)
					{
						flag = val != currentCoordinate.Value;
						if (flag && KoikatuAPI.EnableDebugLogging)
						{
							KoikatuAPI.Logger.LogMessage((object)$"Changed coord of character {((ChaFile)(object)((ChaInfo)target).chaFile).GetFancyCharacterName()} to {val}");
						}
					}
					if (flag)
					{
						currentCoordinate.OnNext(val);
					}
				}
			});
			if (!MakerAPI.InsideMaker)
			{
				((MonoBehaviour)target).StartCoroutine(CoroutineUtils.CreateCoroutine((YieldInstruction)new WaitForEndOfFrame(), delegate
				{
				}, delegate
				{
					ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
					eventLogger.Begin("CreateOrAddBehaviours", GetLogName((ChaFile)(object)((ChaInfo)target).chaFile));
					OnCharacterReloaded(target, eventLogger);
					eventLogger.End();
				}));
			}
		}

		private static void OnCardBeingSaved(ChaFile chaFile)
		{
			GameMode currentGameMode = KoikatuAPI.GetCurrentGameMode();
			ChaControl val = ((currentGameMode == GameMode.Maker) ? MakerAPI.GetCharacterControl() : chaFile.GetChaControl());
			if ((Object)(object)val == (Object)null)
			{
				if (GameAPI.GameBeingSaved)
				{
					KoikatuAPI.Logger.LogWarning((object)("Could not find chaControl responsible for this chaFile! The save event will NOT be triggered for " + GetLogName(chaFile)));
					return;
				}
				KoikatuAPI.Logger.LogWarning((object)"Could not find chaControl responsible for this chaFile! Triggering the save event on all chaControls!");
			}
			OnCardBeingSaved(val, currentGameMode);
		}

		private static void OnCardBeingSaved(ChaControl chaControl, GameMode gamemode)
		{
			string logName = GetLogName((ChaFile)(object)((chaControl != null) ? ((ChaInfo)chaControl).chaFile : null));
			KoikatuAPI.Logger.LogDebug((object)("Character save: " + logName));
			ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
			eventLogger.Begin("OnCardBeingSaved", logName);
			foreach (CharaCustomFunctionController behaviour in GetBehaviours(chaControl))
			{
				eventLogger.PluginStart();
				behaviour.OnCardBeingSavedInternal(gamemode);
				eventLogger.PluginEnd((MonoBehaviour)(object)behaviour);
			}
			eventLogger.End();
		}

		private static void ReloadChara(ChaControl chaControl = null)
		{
			if (IsCurrentlyReloading(chaControl))
			{
				return;
			}
			if ((Object)(object)chaControl == (Object)null)
			{
				_currentlyReloading.UnionWith(ChaControls);
			}
			else
			{
				_currentlyReloading.Add(chaControl);
			}
			string logName = GetLogName((ChaFile)(object)((chaControl != null) ? ((ChaInfo)chaControl).chaFile : null));
			KoikatuAPI.Logger.LogDebug((object)("Character load/reload: " + logName));
			ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
			eventLogger.Begin("ReloadChara", logName);
			GameMode currentGameMode = KoikatuAPI.GetCurrentGameMode();
			foreach (CharaCustomFunctionController behaviour in GetBehaviours(chaControl))
			{
				eventLogger.PluginStart();
				behaviour.OnReloadInternal(currentGameMode);
				eventLogger.PluginEnd((MonoBehaviour)(object)behaviour);
			}
			OnCharacterReloaded(chaControl, eventLogger);
			if (MakerAPI.InsideAndLoaded)
			{
				MakerAPI.OnReloadInterface(chaControl, new CharaReloadEventArgs(chaControl), eventLogger);
			}
			eventLogger.End();
			if ((Object)(object)chaControl == (Object)null)
			{
				_currentlyReloading.Clear();
			}
			else
			{
				_currentlyReloading.Remove(chaControl);
			}
		}

		private static void OnCharacterReloaded(ChaControl chaControl, ApiEventExecutionLogger eventLogger)
		{
			if (CharacterApi.CharacterReloaded != null)
			{
				CharaReloadEventArgs args = new CharaReloadEventArgs(chaControl);
				CharacterApi.CharacterReloaded.SafeInvokeWithLogging(delegate(EventHandler<CharaReloadEventArgs> handler)
				{
					handler(chaControl, args);
				}, "CharacterApi.CharacterReloaded", eventLogger);
			}
		}

		private static bool IsCurrentlyReloading(ChaControl chaControl)
		{
			if (!((Object)(object)chaControl == (Object)null) || _currentlyReloading.Count <= 0)
			{
				return _currentlyReloading.Contains(chaControl);
			}
			return true;
		}

		private static IEnumerator DelayedReloadChara(ChaControl chaControl)
		{
			if (!MakerAPI.InsideMaker && !IsCurrentlyReloading(chaControl))
			{
				yield return null;
				ReloadChara(chaControl);
			}
		}

		private static void OnCoordinateBeingSaved(ChaControl character, ChaFileCoordinate coordinateFile)
		{
			ChaControl obj = character;
			string logName = GetLogName((ChaFile)(object)((obj != null) ? ((ChaInfo)obj).chaFile : null));
			KoikatuAPI.Logger.LogDebug((object)$"Saving coord \"{coordinateFile.coordinateName}\" to chara \"{logName}\" / {(object)(CoordinateType)((ChaInfo)character).fileStatus.coordinateType}");
			ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
			eventLogger.Begin("OnCoordinateBeingSaved", logName);
			foreach (CharaCustomFunctionController behaviour in GetBehaviours(character))
			{
				eventLogger.PluginStart();
				behaviour.OnCoordinateBeingSavedInternal(coordinateFile);
				eventLogger.PluginEnd((MonoBehaviour)(object)behaviour);
			}
			CoordinateEventArgs args = new CoordinateEventArgs(character, coordinateFile);
			CharacterApi.CoordinateSaving.SafeInvokeWithLogging(delegate(EventHandler<CoordinateEventArgs> handler)
			{
				handler(character, args);
			}, "CoordinateSaving", eventLogger);
			eventLogger.End();
		}

		private static void OnCoordinateBeingLoaded(ChaControl character, ChaFileCoordinate coordinateFile)
		{
			ChaControl obj = character;
			string logName = GetLogName((ChaFile)(object)((obj != null) ? ((ChaInfo)obj).chaFile : null));
			KoikatuAPI.Logger.LogDebug((object)$"Loading coord \"{coordinateFile.coordinateName}\" to chara \"{logName}\" / {(object)(CoordinateType)((ChaInfo)character).fileStatus.coordinateType}");
			ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
			eventLogger.Begin("OnCoordinateBeingLoaded", logName);
			foreach (CharaCustomFunctionController behaviour in GetBehaviours(character))
			{
				eventLogger.PluginStart();
				behaviour.OnCoordinateBeingLoadedInternal(coordinateFile);
				eventLogger.PluginEnd((MonoBehaviour)(object)behaviour);
			}
			CoordinateEventArgs args = new CoordinateEventArgs(character, coordinateFile);
			CharacterApi.CoordinateLoaded.SafeInvokeWithLogging(delegate(EventHandler<CoordinateEventArgs> handler)
			{
				handler(character, args);
			}, "CoordinateLoaded", eventLogger);
			if (MakerAPI.InsideAndLoaded)
			{
				MakerAPI.OnReloadInterface(character, args, eventLogger);
			}
			eventLogger.End();
		}

		private static string GetLogName(ChaFile chaFile)
		{
			if (chaFile != null)
			{
				return chaFile.GetFancyCharacterName() + " from " + (string.IsNullOrEmpty(chaFile.charaFileName) ? "Unknown" : chaFile.charaFileName);
			}
			return "NULL / ALL CHARACTERS";
		}
	}
	/// <summary>
	/// Extensions for use with ChaControl, ChaFile and similar
	/// </summary>
	public static class CharacterExtensions
	{
		/// <summary>
		/// Function for pulling data from a controller to be set to a maker control.
		/// </summary>
		/// <typeparam name="TController">Type of a custom character function controller.</typeparam>
		/// <typeparam name="TValue">Type of the value used by the control.</typeparam>
		/// <param name="controller">Controller to pull the value from.</param>
		public delegate TValue GetValueForInterface<in TController, out TValue>(TController controller) where TController : CharaCustomFunctionController;

		/// <summary>
		/// Function for pushing data from a control to be set in a controller.
		/// </summary>
		/// <typeparam name="TController">Type of a custom character function controller.</typeparam>
		/// <typeparam name="TValue">Type of the value used by the control.</typeparam>
		/// <param name="controller">Controller to push the value to.</param>
		/// <param name="value">Value to be pushed to the controller.</param>
		public delegate void SetValueToController<in TController, in TValue>(TController controller, TValue value) where TController : CharaCustomFunctionController;

		internal static readonly WeakKeyDictionary<ChaFile, string> ChaFileFullPathLookup = new WeakKeyDictionary<ChaFile, string>();

		public static ChaControl GetChaControl(this ChaFile chaFile)
		{
			if (chaFile == null)
			{
				return null;
			}
			ChaControl val = CharacterApi.ChaControls.FirstOrDefault((ChaControl control) => (object)((ChaInfo)control).chaFile == chaFile);
			if ((Object)(object)val != (Object)null)
			{
				return val;
			}
			Player player = Game.Player;
			if ((object)((player != null) ? ((CharaData)player).charFile : null) != chaFile)
			{
				Heroine obj = Game.HeroineList.FirstOrDefault((Heroine h) => (object)((CharaData)h).charFile == chaFile);
				if (obj == null)
				{
					return null;
				}
				return ((CharaData)obj).chaCtrl;
			}
			return ((CharaData)Game.Player).chaCtrl;
		}

		public static string GetFancyCharacterName(this ChaFile chaFile, bool describeIfEmpty = true)
		{
			if (chaFile != null)
			{
				ChaFileParameter parameter = chaFile.parameter;
				if (((parameter != null) ? parameter.fullname : null) != null)
				{
					string text = chaFile.parameter.fullname.Trim();
					if (text.Length == 0)
					{
						if (!describeIfEmpty)
						{
							return string.Empty;
						}
						return "[NO NAME]";
					}
					TranslationHelper.TryTranslate(text, out var translatedText);
					if (translatedText != null)
					{
						translatedText = translatedText.Trim();
						if (translatedText.Length > 0 && text != translatedText)
						{
							return translatedText + " (" + text + ")";
						}
					}
					return text;
				}
			}
			if (!describeIfEmpty)
			{
				return string.Empty;
			}
			return "[NULL]";
		}

		/// <summary>
		/// Synchronize this maker control to the state of your custom <see cref="T:KKAPI.Chara.CharaCustomFunctionController" />.
		/// When the control's value changes the change is sent to the controller, and when the character is reloaded 
		/// the change is automatically pulled from the controller into the control.
		/// </summary>
		/// <param name="guiEntry">Control to bind</param>
		/// <param name="getValue">Function that extracts the new value of the control from the controller.</param>
		/// <param name="setValue">Function that sets the new value from the control on the controller.</param>
		/// <typeparam name="TController">Type of the custom controller to bind the control to.</typeparam>
		/// <typeparam name="TValue">Type of the value used by the control.</typeparam>
		/// <exception cref="T:System.InvalidOperationException">The controller has not been registered in CharacterApi.</exception>
		/// <exception cref="T:System.ArgumentNullException">Any of the parameters is null.</exception>
		public static void BindToFunctionController<TController, TValue>(this BaseEditableGuiEntry<TValue> guiEntry, GetValueForInterface<TController, TValue> getValue, SetValueToController<TController, TValue> setValue) where TController : CharaCustomFunctionController
		{
			if (guiEntry == null)
			{
				throw new ArgumentNullException("guiEntry");
			}
			if (getValue == null)
			{
				throw new ArgumentNullException("getValue");
			}
			if (setValue == null)
			{
				throw new ArgumentNullException("setValue");
			}
			guiEntry.ThrowIfDisposed("guiEntry");
			Type controllerType = typeof(TController);
			if (!CharacterApi.RegisteredHandlers.Select((CharacterApi.ControllerRegistration x) => x.ControllerType).Contains(controllerType))
			{
				throw new InvalidOperationException("The controller " + controllerType.FullName + " has not been registered in CharacterApi");
			}
			ObservableExtensions.Subscribe<TValue>(guiEntry.ValueChanged, (Action<TValue>)OnValueChanged);
			MakerAPI.ReloadCustomInterface += OnReloadInterface;
			MakerAPI.MakerExiting += OnCleanup;
			void OnCleanup(object sender, EventArgs args)
			{
				MakerAPI.ReloadCustomInterface -= OnReloadInterface;
				MakerAPI.MakerExiting -= OnCleanup;
			}
			void OnReloadInterface(object sender, EventArgs args)
			{
				try
				{
					TController controller = (TController)(CharaCustomFunctionController)(object)((Component)MakerAPI.GetCharacterControl()).GetComponent(controllerType);
					guiEntry.Value = getValue(controller);
				}
				catch (Exception)
				{
				}
			}
			void OnValueChanged(TValue newVal)
			{
				try
				{
					TController controller = (TController)(CharaCustomFunctionController)(object)((Component)MakerAPI.GetCharacterControl()).GetComponent(controllerType);
					setValue(controller, newVal);
				}
				catch (Exception)
				{
				}
			}
		}

		public static string GetSourceFilePath(this ChaFile chaFile)
		{
			ChaFileFullPathLookup.TryGetValue(chaFile, out var value);
			return value;
		}
	}
	/// <summary>
	/// Base type for custom character extensions.
	/// It provides many useful methods that abstract away the nasty hooks needed to figure out when
	/// a character is changed or how to save and load your custom data to the character card.
	///
	/// This controller is a MonoBehaviour that is added to root gameObjects of ALL characters spawned into the game. 
	/// It's recommended to not use constructors, Awake or Start in controllers. Use <see cref="M:KKAPI.Chara.CharaCustomFunctionController.OnReload(KKAPI.GameMode,System.Boolean)" /> instead.
	/// </summary>
	public abstract class CharaCustomFunctionController : MonoBehaviour
	{
		private bool _wasLoaded;

		/// <summary>
		/// ChaControl of the character this controller is attached to. It's on the same gameObject as this controller.
		/// </summary>
		public ChaControl ChaControl { get; private set; }

		/// <summary>
		/// ChaFile of the character this controller is attached to.
		/// </summary>
		public ChaFileControl ChaFileControl => ((ChaInfo)ChaControl).chaFile;

		/// <summary>
		/// ID used for extended data by this controller. It's set when registering the controller
		/// with <see cref="M:KKAPI.Chara.CharacterApi.RegisterExtraBehaviour``1(System.String)" />
		/// </summary>
		public string ExtendedDataId => ControllerRegistration.ExtendedDataId;

		/// <summary>
		/// Definition of this kind of function controllers.
		/// </summary>
		public CharacterApi.ControllerRegistration ControllerRegistration { get; internal set; }

		/// <summary>
		/// True if this controller has been initialized
		/// </summary>
		public bool Started { get; private set; }

		/// <summary>
		/// Currently selected clothes on this character. Can subscribe to listen for changes.
		/// </summary>
		public BehaviorSubject<CoordinateType> CurrentCoordinate { get; private set; }

		/// <summary>
		/// Get extended data based on supplied ExtendedDataId. When in chara maker loads data from character that's being loaded. 
		/// This should be used inside the <see cref="M:KKAPI.Chara.CharaCustomFunctionController.OnReload(KKAPI.GameMode,System.Boolean)" /> event.
		/// Consider using one of the other "Get___ExtData" and "Set___ExtData" methods instead since they are more reliable and handle copying and transferring outfits and they conform to built in maker load toggles.
		/// </summary>
		public PluginData GetExtendedData()
		{
			return GetExtendedData(getFromLoadedChara: true);
		}

		/// <summary>
		/// Get extended data of the current character by using the ID you specified when registering this controller.
		/// This should be used inside the <see cref="M:KKAPI.Chara.CharaCustomFunctionController.OnReload(KKAPI.GameMode,System.Boolean)" /> event.
		/// Consider using one of the other "Get___ExtData" and "Set___ExtData" methods instead since they are more reliable and handle copying and transferring outfits and they conform to built in maker load toggles.
		/// </summary>
		/// <param name="getFromLoadedChara">If true, when in chara maker load data from character that's being loaded. 
		/// When outside maker or false, always grab current character's data.</param>
		public PluginData GetExtendedData(bool getFromLoadedChara)
		{
			if (ExtendedDataId == null)
			{
				throw new ArgumentException("ExtendedDataId");
			}
			ChaFile val = (ChaFile)(getFromLoadedChara ? (((object)MakerAPI.LastLoadedChaFile) ?? ((object)ChaFileControl)) : ChaFileControl);
			return ExtendedSave.GetExtendedDataById(val, ExtendedDataId);
		}

		/// <summary>
		/// Save your custom data to the character card under the ID you specified when registering this controller.
		/// This should be used inside the <see cref="M:KKAPI.Chara.CharaCustomFunctionController.OnCardBeingSaved(KKAPI.GameMode)" /> event.
		/// Consider using one of the other "Get___ExtData" and "Set___ExtData" methods instead since they are more reliable and handle copying and transferring outfits and they conform to built in maker load toggles.
		/// </summary>
		/// <param name="data">Your custom data to be written to the character card. Can be null to remove the data.</param>
		public void SetExtendedData(PluginData data)
		{
			if (ExtendedDataId == null)
			{
				throw new ArgumentException("ExtendedDataId");
			}
			ExtendedSave.SetExtendedDataById((ChaFile)(object)ChaFileControl, ExtendedDataId, data);
			if (KoikatuAPI.GetCurrentGameMode() != GameMode.MainGame)
			{
				return;
			}
			Heroine heroine = ChaControl.GetHeroine();
			if (heroine != null)
			{
				ExtendedSave.SetExtendedDataById((ChaFile)(object)((CharaData)heroine).charFile, ExtendedDataId, data);
				if ((Object)(object)ChaControl != (Object)(object)((CharaData)heroine).chaCtrl)
				{
					ExtendedSave.SetExtendedDataById((ChaFile)(object)((ChaInfo)((CharaData)heroine).chaCtrl).chaFile, ExtendedDataId, data);
					CharacterApi.Hooks.SetDirty((CharaData)(object)heroine, dirty: true);
				}
				NPC nPC = heroine.GetNPC();
				if ((Object)(object)nPC != (Object)null && (Object)(object)((Base)nPC).chaCtrl != (Object)null && (Object)(object)((Base)nPC).chaCtrl != (Object)(object)ChaControl && (Object)(object)((Base)nPC).chaCtrl != (Object)(object)((CharaData)heroine).chaCtrl)
				{
					ExtendedSave.SetExtendedDataById((ChaFile)(object)((ChaInfo)((Base)nPC).chaCtrl).chaFile, ExtendedDataId, data);
					CharacterApi.Hooks.SetDirty((CharaData)(object)heroine, dirty: true);
				}
				return;
			}
			Player player = ChaControl.GetPlayer();
			if (player != null)
			{
				ExtendedSave.SetExtendedDataById((ChaFile)(object)((CharaData)player).charFile, ExtendedDataId, data);
				if ((Object)(object)ChaControl != (Object)(object)((CharaData)player).chaCtrl)
				{
					ExtendedSave.SetExtendedDataById((ChaFile)(object)((ChaInfo)((CharaData)player).chaCtrl).chaFile, ExtendedDataId, data);
					CharacterApi.Hooks.SetDirty((CharaData)(object)player, dirty: true);
				}
			}
		}

		public PluginData GetCoordinateExtendedData(ChaFileCoordinate coordinate)
		{
			if (coordinate == null)
			{
				throw new ArgumentNullException("coordinate");
			}
			if (ExtendedDataId == null)
			{
				throw new ArgumentException("ExtendedDataId");
			}
			return ExtendedSave.GetExtendedDataById(coordinate, ExtendedDataId);
		}

		public void SetCoordinateExtendedData(ChaFileCoordinate coordinate, PluginData data)
		{
			if (coordinate == null)
			{
				throw new ArgumentNullException("coordinate");
			}
			if (ExtendedDataId == null)
			{
				throw new ArgumentException("ExtendedDataId");
			}
			ExtendedSave.SetExtendedDataById(coordinate, ExtendedDataId, data);
		}

		/// <summary>
		/// Fired when the character information is being saved.
		/// It handles all types of saving (to character card, to a scene etc.)
		/// Write any of your extended data in this method by using <see cref="M:KKAPI.Chara.CharaCustomFunctionController.SetExtendedData(ExtensibleSaveFormat.PluginData)" />.
		/// Avoid reusing old PluginData since we might no longer be pointed to the same character.
		/// </summary>
		protected abstract void OnCardBeingSaved(GameMode currentGameMode);

		internal void OnCardBeingSavedInternal()
		{
			OnCardBeingSavedInternal(KoikatuAPI.GetCurrentGameMode());
		}

		internal void OnCardBeingSavedInternal(GameMode gamemode)
		{
			if (!_wasLoaded)
			{
				KoikatuAPI.Logger.LogWarning((object)("Tried to save card before it was loaded - " + ((ChaFile)(object)ChaFileControl).GetFancyCharacterName()));
				return;
			}
			try
			{
				OnCardBeingSaved(gamemode);
			}
			catch (Exception ex)
			{
				KoikatuAPI.Logger.LogError((object)ex);
			}
		}

		/// <summary>
		/// OnReload is fired whenever the character's state needs to be updated.
		/// This might be beacuse the character was just loaded into the game, 
		/// was replaced with a different character, etc.
		/// Use this method instead of Awake and Start. It will always get called
		/// before other methods, but after the character is in a usable state.
		/// WARNING: Make sure to completely reset your state in this method!
		///          Assume that all of your variables are no longer valid!
		/// </summary>
		/// <param name="currentGameMode">Game mode we are currently in</param>
		/// <param name="maintainState">If true, the current state should be preserved.
		/// Do not load new extended data, instead reuse what you currently have or do nothing.</param>
		protected virtual void OnReload(GameMode currentGameMode, bool maintainState)
		{
		}

		/// <summary>
		/// OnReload is fired whenever the character's state needs to be updated.
		/// This might be beacuse the character was just loaded into the game, 
		/// was replaced with a different character, etc.
		/// Use this method instead of Awake and Start. It will always get called
		/// before other methods, but after the character is in a usable state.
		/// WARNING: Make sure to completely reset your state in this method!
		///          Assume that all of your variables are no longer valid!
		/// WARNING: Will not get fired if disabled in <see cref="P:KKAPI.Chara.CharacterApi.RegisteredHandlers" />, 
		/// use overloads with maintainState parameter in that case.
		/// </summary>
		/// <param name="currentGameMode">Game mode we are currently in</param>
		protected virtual void OnReload(GameMode currentGameMode)
		{
		}

		internal void OnReloadInternal()
		{
			OnReloadInternal(KoikatuAPI.GetCurrentGameMode());
		}

		internal void OnReloadInternal(GameMode currentGameMode)
		{
			if (currentGameMode == GameMode.MainGame)
			{
				CharacterApi.Hooks.SetDirty((CharaData)(object)ChaControl.GetHeroine(), dirty: false);
			}
			try
			{
				if (!ControllerRegistration.MaintainState)
				{
					OnReload(currentGameMode);
				}
				OnReload(currentGameMode, ControllerRegistration.MaintainState);
				_wasLoaded = true;
			}
			catch (Exception ex)
			{
				KoikatuAPI.Logger.LogError((object)ex);
			}
		}

		protected virtual void OnCoordinateBeingSaved(ChaFileCoordinate coordinate)
		{
		}

		internal void OnCoordinateBeingSavedInternal(ChaFileCoordinate coordinate)
		{
			if (!_wasLoaded)
			{
				KoikatuAPI.Logger.LogWarning((object)("Tried to save coordinate before the character was loaded - " + ((ChaFile)ChaFileControl).charaFileName));
			}
			try
			{
				OnCoordinateBeingSaved(coordinate);
			}
			catch (Exception ex)
			{
				KoikatuAPI.Logger.LogError((object)ex);
			}
		}

		protected virtual void OnCoordinateBeingLoaded(ChaFileCoordinate coordinate, bool maintainState)
		{
		}

		protected virtual void OnCoordinateBeingLoaded(ChaFileCoordinate coordinate)
		{
		}

		internal void OnCoordinateBeingLoadedInternal(ChaFileCoordinate coordinate)
		{
			//IL_0029: Unknown result type (might be due to invalid IL or missing references)
			//IL_0048: Expected O, but got Unknown
			if (!_wasLoaded)
			{
				((MonoBehaviour)this).StartCoroutine(((IEnumerator)new WaitUntil((Func<bool>)(() => _wasLoaded))).AppendCo(new Action[1]
				{
					delegate
					{
						OnCoordinateBeingLoadedInternal(coordinate);
					}
				}));
				return;
			}
			try
			{
				if (!ControllerRegistration.MaintainCoordinateState)
				{
					OnCoordinateBeingLoaded(coordinate);
				}
				OnCoordinateBeingLoaded(coordinate, ControllerRegistration.MaintainCoordinateState);
			}
			catch (Exception ex)
			{
				KoikatuAPI.Logger.LogError((object)ex);
			}
		}

		/// <summary>
		/// Warning: When overriding make sure to call the base method at the end of your logic!
		/// </summary>
		protected virtual void Update()
		{
		}

		/// <summary>
		/// Warning: When overriding make sure to call the base method at the end of your logic!
		/// </summary>
		protected virtual void OnDestroy()
		{
			CurrentCoordinate.Dispose();
		}

		/// <summary>
		/// Warning: When overriding make sure to call the base method at the end of your logic!
		/// </summary>
		protected virtual void OnEnable()
		{
			if (Started)
			{
				OnReloadInternal(KoikatuAPI.GetCurrentGameMode());
			}
		}

		/// <summary>
		/// Warning: When overriding make sure to call the base method at the end of your logic!
		/// </summary>
		protected virtual void Awake()
		{
			ChaControl = ((Component)this).GetComponent<ChaControl>();
			CurrentCoordinate = new BehaviorSubject<CoordinateType>((CoordinateType)((ChaInfo)ChaControl).fileStatus.coordinateType);
		}

		/// <summary>
		/// Warning: When overriding make sure to call the base method at the end of your logic!
		/// </summary>
		protected virtual void Start()
		{
			Started = true;
			OnReloadInternal(KoikatuAPI.GetCurrentGameMode());
		}

		private ChaFileCoordinate GetCoordinate(int coordinateId)
		{
			KoikatuAPI.Assert(ChaControl.nowCoordinate != null, "ChaControl.nowCoordinate != null");
			if (coordinateId >= 0)
			{
				return ((ChaFile)ChaFileControl).coordinate[coordinateId];
			}
			return ChaControl.nowCoordinate;
		}

		private ChaFile GetExtDataTargetChaFile(bool setDirty)
		{
			if (KoikatuAPI.GetCurrentGameMode() == GameMode.MainGame)
			{
				Heroine heroine = ChaControl.GetHeroine();
				if (heroine != null)
				{
					if (setDirty)
					{
						CharacterApi.Hooks.SetDirty((CharaData)(object)heroine, dirty: true);
					}
					return (ChaFile)(object)((CharaData)heroine).charFile;
				}
				Player player = ChaControl.GetPlayer();
				if (player != null)
				{
					if (setDirty)
					{
						CharacterApi.Hooks.SetDirty((CharaData)(object)player, dirty: true);
					}
					return (ChaFile)(object)((CharaData)player).charFile;
				}
			}
			return (ChaFile)(object)ChaFileControl;
		}

		/// <summary>
		/// Get extended data for specific clothes.
		/// Do not store this data because it might change without notice, for example when clothing is copied. Always call Get at the point where you need the data, not earlier.
		/// If you change any of the data, remember to call the corresponding Set method or the change might not be saved.
		/// This data is saved alongside game data, which means it is automatically copied and moved as necessary.
		/// If no extended data of this plugin was set yet, this method will return null.
		/// In maker, you can update controls that use this data in the <see cref="E:KKAPI.Maker.MakerAPI.ReloadCustomInterface" /> event.
		/// </summary>
		/// <param name="coordinateId">The coordinate number to open extened data for if the game supports multiple coords (0-indexed). -1 will use the current coordinate.</param>
		public PluginData GetClothesExtData(int coordinateId = -1)
		{
			ChaFileCoordinate coordinate = GetCoordinate(coordinateId);
			KoikatuAPI.Assert(coordinate != null, "coord != null");
			KoikatuAPI.Assert(coordinate.clothes != null, "coord.clothes != null");
			ChaFileClothes clothes = coordinate.clothes;
			PluginData result = default(PluginData);
			Extensions.TryGetExtendedDataById(clothes, ExtendedDataId, ref result);
			return result;
		}

		/// <summary>
		/// Get extended data for a specific accessory.
		/// Do not store this data because it might change without notice, for example when clothing is copied. Always call Get at the point where you need the data, not earlier.
		/// If you change any of the data, remember to call the corresponding Set method or the change might not be saved.
		/// This data is saved alongside game data, which means it is automatically copied and moved as necessary.
		/// If no extended data of this plugin was set yet, this method will return null.
		/// In maker, you can update controls that use this data in the <see cref="E:KKAPI.Maker.MakerAPI.ReloadCustomInterface" /> event.
		/// </summary>
		/// <param name="accessoryPartId">The accessory part number to open extened data for (0-indexed).</param>
		/// <param name="coordinateId">The coordinate number to open extened data for if the game supports multiple coords (0-indexed). -1 will use the current coordinate.</param>
		public PluginData GetAccessoryExtData(int accessoryPartId, int coordinateId = -1)
		{
			ChaFileCoordinate coordinate = GetCoordinate(coordinateId);
			KoikatuAPI.Assert(coordinate != null, "coord != null");
			KoikatuAPI.Assert(coordinate.accessory != null, "coord.accessory != null");
			PartsInfo val = coordinate.accessory.parts[accessoryPartId];
			PluginData result = default(PluginData);
			Extensions.TryGetExtendedDataById(val, ExtendedDataId, ref result);
			return result;
		}

		/// <summary>
		/// Get extended data for character's body (body sliders, tattoos).
		/// Do not store this data because it might change without notice, for example when clothing is copied. Always call Get at the point where you need the data, not earlier.
		/// If you change any of the data, remember to call the corresponding Set method or the change might not be saved.
		/// This data is saved alongside game data, which means it is automatically copied and moved as necessary.
		/// If no extended data of this plugin was set yet, this method will return null.
		/// In maker, you can update controls that use this data in the <see cref="E:KKAPI.Maker.MakerAPI.ReloadCustomInterface" /> event.
		/// </summary>
		public PluginData GetBodyExtData()
		{
			ChaFile extDataTargetChaFile = GetExtDataTargetChaFile(setDirty: false);
			KoikatuAPI.Assert(extDataTargetChaFile.custom != null, "chafile.custom != null");
			KoikatuAPI.Assert(extDataTargetChaFile.custom.body != null, "chafile.custom.body != null");
			PluginData result = default(PluginData);
			Extensions.TryGetExtendedDataById(extDataTargetChaFile.custom.body, ExtendedDataId, ref result);
			return result;
		}

		/// <summary>
		/// Get extended data for character's face (face sliders, eye settings).
		/// Do not store this data because it might change without notice, for example when clothing is copied. Always call Get at the point where you need the data, not earlier.
		/// If you change any of the data, remember to call the corresponding Set method or the change might not be saved.
		/// This data is saved alongside game data, which means it is automatically copied and moved as necessary.
		/// If no extended data of this plugin was set yet, this method will return null.
		/// In maker, you can update controls that use this data in the <see cref="E:KKAPI.Maker.MakerAPI.ReloadCustomInterface" /> event.
		/// </summary>
		public PluginData GetFaceExtData()
		{
			ChaFile extDataTargetChaFile = GetExtDataTargetChaFile(setDirty: false);
			KoikatuAPI.Assert(extDataTargetChaFile.custom != null, "chafile.custom != null");
			KoikatuAPI.Assert(extDataTargetChaFile.custom.face != null, "chafile.custom.face != null");
			PluginData result = default(PluginData);
			Extensions.TryGetExtendedDataById(extDataTargetChaFile.custom.face, ExtendedDataId, ref result);
			return result;
		}

		/// <summary>
		/// Get extended data for character's parameters (personality, preferences, traits).
		/// Do not store this data because it might change without notice, for example when clothing is copied. Always call Get at the point where you need the data, not earlier.
		/// If you change any of the data, remember to call the corresponding Set method or the change might not be saved.
		/// This data is saved alongside game data, which means it is automatically copied and moved as necessary.
		/// If no extended data of this plugin was set yet, this method will return null.
		/// In maker, you can update controls that use this data in the <see cref="E:KKAPI.Maker.MakerAPI.ReloadCustomInterface" /> event.
		/// </summary>
		public PluginData GetParameterExtData()
		{
			ChaFile extDataTargetChaFile = GetExtDataTargetChaFile(setDirty: false);
			KoikatuAPI.Assert(extDataTargetChaFile.parameter != null, "chafile.parameter != null");
			PluginData result = default(PluginData);
			Extensions.TryGetExtendedDataById(extDataTargetChaFile.parameter, ExtendedDataId, ref result);
			return result;
		}

		/// <summary>
		/// Set extended data for specific clothes.
		/// Always call Set right after changing any of the data, or the change might not be saved if the data is changed for whatever reason (clothing change, reload, etc.)
		/// This data is saved alongside game data, which means it is automatically copied and moved as necessary.
		/// </summary>
		/// <param name="data">Extended data to save.</param>
		/// <param name="coordinateId">The coordinate number to open extened data for if the game supports multiple coords (0-indexed). -1 will use the current coordinate.</param>
		public void SetClothesExtData(PluginData data, int coordinateId = -1)
		{
			ChaFileCoordinate coordinate = GetCoordinate(coordinateId);
			KoikatuAPI.Assert(coordinate != null, "coord != null");
			KoikatuAPI.Assert(coordinate.clothes != null, "coord.clothes != null");
			ChaFileClothes clothes = coordinate.clothes;
			Extensions.SetExtendedDataById(clothes, ExtendedDataId, data);
		}

		/// <summary>
		/// Set extended data for a specific accessory.
		/// Always call Set right after changing any of the data, or the change might not be saved if the data is changed for whatever reason (clothing change, reload, etc.)
		/// This data is saved alongside game data, which means it is automatically copied and moved as necessary.
		/// </summary>
		/// <param name="data">Extended data to save.</param>
		/// <param name="accessoryPartId">The accessory part number to open extened data for (0-indexed).</param>
		/// <param name="coordinateId">The coordinate number to open extened data for if the game supports multiple coords (0-indexed). -1 will use the current coordinate.</param>
		public void SetAccessoryExtData(PluginData data, int accessoryPartId, int coordinateId = -1)
		{
			ChaFileCoordinate coordinate = GetCoordinate(coordinateId);
			KoikatuAPI.Assert(coordinate != null, "coord != null");
			KoikatuAPI.Assert(coordinate.accessory != null, "coord.accessory != null");
			PartsInfo val = coordinate.accessory.parts[accessoryPartId];
			Extensions.SetExtendedDataById(val, ExtendedDataId, data);
		}

		/// <summary>
		/// Set extended data for character's body (body sliders, tattoos).
		/// Always call Set right after changing any of the data, or the change might not be saved if the data is changed for whatever reason (clothing change, reload, etc.)
		/// This data is saved alongside game data, which means it is automatically copied and moved as necessary.
		/// </summary>
		/// <param name="data">Extended data to save.</param>
		public void SetBodyExtData(PluginData data)
		{
			ChaFile extDataTargetChaFile = GetExtDataTargetChaFile(setDirty: true);
			KoikatuAPI.Assert(extDataTargetChaFile.custom != null, "chafile.custom != null");
			KoikatuAPI.Assert(extDataTargetChaFile.custom.body != null, "chafile.custom.body != null");
			Extensions.SetExtendedDataById(extDataTargetChaFile.custom.body, ExtendedDataId, data);
			if ((object)extDataTargetChaFile != ChaFileControl)
			{
				Extensions.SetExtendedDataById(((ChaFile)ChaFileControl).custom.body, ExtendedDataId, data);
			}
		}

		/// <summary>
		/// Set extended data for character's face (face sliders, eye settings).
		/// Always call Set right after changing any of the data, or the change might not be saved if the data is changed for whatever reason (clothing change, reload, etc.)
		/// This data is saved alongside game data, which means it is automatically copied and moved as necessary.
		/// </summary>
		/// <param name="data">Extended data to save.</param>
		public void SetFaceExtData(PluginData data)
		{
			ChaFile extDataTargetChaFile = GetExtDataTargetChaFile(setDirty: true);
			KoikatuAPI.Assert(extDataTargetChaFile.custom != null, "chafile.custom != null");
			KoikatuAPI.Assert(extDataTargetChaFile.custom.face != null, "chafile.custom.face != null");
			Extensions.SetExtendedDataById(extDataTargetChaFile.custom.face, ExtendedDataId, data);
			if ((object)extDataTargetChaFile != ChaFileControl)
			{
				Extensions.SetExtendedDataById(((ChaFile)ChaFileControl).custom.face, ExtendedDataId, data);
			}
		}

		/// <summary>
		/// Set extended data for character's parameters (personality, preferences, traits).
		/// Always call Set right after changing any of the data, or the change might not be saved if the data is changed for whatever reason (clothing change, reload, etc.)
		/// This data is saved alongside game data, which means it is automatically copied and moved as necessary.
		/// </summary>
		/// <param name="data">Extended data to save.</param>
		public void SetParameterExtData(PluginData data)
		{
			ChaFile extDataTargetChaFile = GetExtDataTargetChaFile(setDirty: true);
			KoikatuAPI.Assert(extDataTargetChaFile.parameter != null, "chafile.parameter != null");
			Extensions.SetExtendedDataById(extDataTargetChaFile.parameter, ExtendedDataId, data);
			if ((object)extDataTargetChaFile != ChaFileControl)
			{
				Extensions.SetExtendedDataById(((ChaFile)ChaFileControl).parameter, ExtendedDataId, data);
			}
		}
	}
	/// <summary>
	/// Event arguments used by character reload events
	/// </summary>
	public sealed class CharaReloadEventArgs : EventArgs
	{
		/// <summary>
		/// Can be null when all characters in a scene are reloaded
		/// </summary>
		public ChaControl ReloadedCharacter { get; }

		public CharaReloadEventArgs(ChaControl reloadedCharacter)
		{
			ReloadedCharacter = reloadedCharacter;
		}
	}
	/// <summary>
	/// Fired in events that deal with coordinate cards
	/// </summary>
	public sealed class CoordinateEventArgs : EventArgs
	{
		/// <summary>
		/// Character the coordinate was loaded to
		/// </summary>
		public ChaControl Character { get; }

		/// <summary>
		/// The loaded coordinate
		/// </summary>
		public ChaFileCoordinate LoadedCoordinate { get; }

		public CoordinateEventArgs(ChaControl character, ChaFileCoordinate loadedCoordinate)
		{
			Character = character;
			LoadedCoordinate = loadedCoordinate;
		}

		/// <summary>
		/// Get all exrtended data assigned to this coordinate card
		/// </summary>
		public Dictionary<string, PluginData> GetCoordinateExtData()
		{
			return ExtendedSave.GetAllExtendedData(LoadedCoordinate);
		}

		/// <summary>
		/// Set extended data for this coordinate card
		/// </summary>
		/// <param name="dataId">Key to save the data under (usually plugin GUID)</param>
		/// <param name="data">Data to set</param>
		public void SetCoordinateExtData(string dataId, PluginData data)
		{
			ExtendedSave.SetExtendedDataById(LoadedCoordinate, dataId, data);
		}
	}
	internal sealed class TestCharaCustomFunctionController : CharaCustomFunctionController
	{
		public string id;

		public static int No;

		protected override void OnCardBeingSaved(GameMode currentGameMode)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0027: Expected O, but got Unknown
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			//IL_002d: Unknown result type (might be due to invalid IL or missing references)
			//IL_004e: Expected O, but got Unknown
			//IL_004f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0054: Unknown result type (might be due to invalid IL or missing references)
			//IL_0075: Expected O, but got Unknown
			//IL_0076: Unknown result type (might be due to invalid IL or missing references)
			//IL_007b: Unknown result type (might be due to invalid IL or missing references)
			//IL_009c: Expected O, but got Unknown
			SetParameterExtData(new PluginData
			{
				data = new Dictionary<string, object> { { "id", id } }
			});
			SetBodyExtData(new PluginData
			{
				data = new Dictionary<string, object> { { "id", id } }
			});
			SetFaceExtData(new PluginData
			{
				data = new Dictionary<string, object> { { "id", id } }
			});
			SetExtendedData(new PluginData
			{
				data = new Dictionary<string, object> { { "id", id } }
			});
			Console.WriteLine("Save ID to ext data - " + id + "  |  Chara - " + ((Object)base.ChaControl).name);
			KoikatuAPI.Logger.LogWarning((object)$"event:OnCardBeingSaved  chara:{((Object)base.ChaControl).name}  currentGameMode:{currentGameMode}");
		}

		protected override void OnReload(GameMode currentGameMode, bool maintainState)
		{
			//IL_01e2: Unknown result type (might be due to invalid IL or missing references)
			//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
			//IL_0208: Expected O, but got Unknown
			//IL_0209: Unknown result type (might be due to invalid IL or missing references)
			//IL_020e: Unknown result type (might be due to invalid IL or missing references)
			//IL_022f: Expected O, but got Unknown
			//IL_0230: Unknown result type (might be due to invalid IL or missing references)
			//IL_0235: Unknown result type (might be due to invalid IL or missing references)
			//IL_0256: Expected O, but got Unknown
			//IL_0257: Unknown result type (might be due to invalid IL or missing references)
			//IL_025c: Unknown result type (might be due to invalid IL or missing references)
			//IL_027d: Expected O, but got Unknown
			PluginData extendedData = GetExtendedData();
			PluginData bodyExtData = GetBodyExtData();
			PluginData parameterExtData = GetParameterExtData();
			PluginData faceExtData = GetFaceExtData();
			KoikatuAPI.Assert((extendedData == null && bodyExtData == null && parameterExtData == null && faceExtData == null) || (extendedData != null && bodyExtData != null && parameterExtData != null && faceExtData != null), "ext data not lining up");
			if (extendedData != null)
			{
				KoikatuAPI.Assert(bodyExtData != null, "b != null");
				KoikatuAPI.Assert(parameterExtData != null, "c != null");
				KoikatuAPI.Assert(faceExtData != null, "d != null");
				string text = extendedData.data["id"] as string;
				KoikatuAPI.Assert(text == bodyExtData?.data["id"] as string, "a.data[\"id\"] == b.data[\"id\"]");
				KoikatuAPI.Assert(text == parameterExtData?.data["id"] as string, "a.data[\"id\"] == c.data[\"id\"]");
				KoikatuAPI.Assert(text == faceExtData?.data["id"] as string, "a.data[\"id\"] == d.data[\"id\"]");
				Console.WriteLine("ID get from ext data - " + text + "  |  Old ID - " + id + "  |  Chara - " + ((Object)base.ChaControl).name);
				id = text;
			}
			if (id == null)
			{
				id = $"{No++} - {SceneApi.GetLoadSceneName()} - {SceneApi.GetAddSceneName()}";
				Console.WriteLine("New ID assigned - " + id + "  |  Chara - " + ((Object)base.ChaControl).name + " | " + ((ChaFile)(object)base.ChaFileControl).GetFancyCharacterName());
				SetParameterExtData(new PluginData
				{
					data = new Dictionary<string, object> { { "id", id } }
				});
				SetBodyExtData(new PluginData
				{
					data = new Dictionary<string, object> { { "id", id } }
				});
				SetFaceExtData(new PluginData
				{
					data = new Dictionary<string, object> { { "id", id } }
				});
				SetExtendedData(new PluginData
				{
					data = new Dictionary<string, object> { { "id", id } }
				});
			}
			KoikatuAPI.Logger.LogWarning((object)$"event:OnReload  chara:{((Object)base.ChaControl).name}  currentGameMode:{currentGameMode}  maintainState:{maintainState}");
		}

		protected override void OnCoordinateBeingLoaded(ChaFileCoordinate coordinate, bool maintainState)
		{
			KoikatuAPI.Logger.LogWarning((object)$"event:OnCoordinateBeingLoaded  chara:{((Object)base.ChaControl).name}  coordinate:{((coordinate != null) ? coordinate.coordinateFileName : null)}; maintainState:{maintainState}");
		}

		protected override void OnCoordinateBeingSaved(ChaFileCoordinate coordinate)
		{
			KoikatuAPI.Logger.LogWarning((object)("event:OnCoordinateBeingSaved  chara:" + ((Object)base.ChaControl).name + "  coordinate:" + ((coordinate != null) ? coordinate.coordinateFileName : null)));
		}
	}
}
namespace KKAPI.Maker
{
	/// <summary>
	/// Event args for accessory copy events.
	/// </summary>
	public class AccessoryCopyEventArgs : EventArgs
	{
		/// <summary>
		/// Indexes of accessories that were selected to be copied.
		/// </summary>
		public IEnumerable<int> CopiedSlotIndexes { get; }

		/// <summary>
		/// Coordinate the accessories are copied from.
		/// </summary>
		public CoordinateType CopySource { get; }

		/// <summary>
		/// Coordinate the accessories are copied into.
		/// </summary>
		public CoordinateType CopyDestination { get; }

		public AccessoryCopyEventArgs(IEnumerable<int> copiedSlotIndexes, CoordinateType copySource, CoordinateType copyDestination)
		{
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			//IL_001e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_0025: Unknown result type (might be due to invalid IL or missing references)
			CopiedSlotIndexes = copiedSlotIndexes ?? throw new ArgumentNullException("copiedSlotIndexes");
			CopySource = copySource;
			CopyDestination = copyDestination;
		}
	}
	/// <summary>
	/// Event argument used for when texture save type for cards is changed
	/// </summary>
	public sealed class CharaTextureSaveTypeChangedEventArgs : EventArgs
	{
		/// <summary>
		/// The new state of the setting
		/// </summary>
		public CharaTextureSaveType NewSetting { get; }

		public CharaTextureSaveTypeChangedEventArgs(CharaTextureSaveType saveType)
		{
			NewSetting = saveType;
		}
	}
	/// <summary>
	/// API for global toggling of locally saved textures in Maker.
	/// This module is activated only if Activate is called, SaveType is read / set, or if an action is registered to SaveTypeChangedEvent.
	/// </summary>
	public static class CharaLocalTextures
	{
		private class ToggleValidator : MonoBehaviour
		{
			private Toggle tglBundled;

			private Toggle tglLocal;

			public void Register(Toggle tglBundled, Toggle tglLocal)
			{
				this.tglBundled = tglBundled;
				this.tglLocal = tglLocal;
			}

			private void OnEnable()
			{
				if ((Object)(object)tglBundled != (Object)null && SaveType == CharaTextureSaveType.Bundled)
				{
					tglBundled.isOn = true;
				}
				else if ((Object)(object)tglLocal != (Object)null && SaveType == CharaTextureSaveType.Local)
				{
					tglLocal.isOn = true;
				}
			}
		}

		/// <summary>
		/// Fired whenever SaveType changes
		/// </summary>
		public static EventHandler<CharaTextureSaveTypeChangedEventArgs> SaveTypeChangedEvent;

		private static bool saveTypeChanging;

		/// <summary>
		/// The type of texture saving that plugins should use
		/// </summary>
		public static CharaTextureSaveType SaveType
		{
			get
			{
				if (!EnableLocalTextureSupport.Value)
				{
					return CharaTextureSaveType.Bundled;
				}
				return ConfTexSaveType.Value;
			}
			set
			{
				if (ConfTexSaveType.Value != value)
				{
					ConfTexSaveType.Value = value;
				}
			}
		}

		internal static ConfigEntry<CharaTextureSaveType> ConfTexSaveType { get; set; }

		internal static ConfigEntry<bool> EnableLocalTextureSupport { get; set; }

		/// <summary>
		/// Activates the LocalTextures API
		/// </summary>
		public static bool Activate()
		{
			try
			{
				SceneTextureSaveType saveType = SceneLocalTextures.SaveType;
			}
			catch
			{
				return false;
			}
			return true;
		}

		static CharaLocalTextures()
		{
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			//IL_004b: Expected O, but got Unknown
			//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b7: Expected O, but got Unknown
			//IL_0166: Unknown result type (might be due to invalid IL or missing references)
			//IL_0170: Expected O, but got Unknown
			EnableLocalTextureSupport = ((BaseUnityPlugin)KoikatuAPI.Instance).Config.Bind<bool>("Local Textures", "Enable local texture support", true, new ConfigDescription("Enable or disable local texture support. When disabled, the local texture UI is hidden and all textures are always stored in cards. Note: Existing local textures will be inaccessible (but not deleted) while this is disabled.", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					IsAdvanced = true,
					Order = 3
				}
			}));
			EnableLocalTextureSupport.SettingChanged += delegate
			{
				OnEnableLocalTextureSupportChanged();
			};
			string text = "Whether external textures used by plugins should be bundled with the card or saved to a local folder.\nWARNING: Cards with local textures save storage space but cannot be shared.";
			ConfTexSaveType = ((BaseUnityPlugin)KoikatuAPI.Instance).Config.Bind<CharaTextureSaveType>("Local Textures", "Card Save Type", CharaTextureSaveType.Bundled, new ConfigDescription(text, (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					IsAdvanced = true,
					Order = 2
				}
			}));
			ConfTexSaveType.SettingChanged += OnSaveTypeChanged;
			MakerAPI.MakerStartedLoading += delegate
			{
				SetupUI();
			};
			if (MakerAPI.InsideAndLoaded)
			{
				SetupUI();
			}
			MakerCardSave.RegisterNewCardSavePathModifier(null, TextureSaveHandlerBase.AddLocalPrefixToCard);
			((BaseUnityPlugin)KoikatuAPI.Instance).Config.Bind<int>("Local Textures", "Audit Local Files", 0, new ConfigDescription("Parse all character / scene files and check for missing or unused local files. Takes a long time if you have many cards and scenes.", (AcceptableValueBase)null, new object[1]
			{
				new ConfigurationManagerAttributes
				{
					CustomDrawer = TextureSaveHandlerBase.AuditOptionDrawer,
					Order = 0,
					HideDefaultButton = true,
					IsAdvanced = true
				}
			}));
			SceneLocalTextures.SaveType.ToString();
		}

		private static void SetTfProps(RectTransform tf, float a, float b, float c, float d, float e, float f, float g, float h, Vector3? scale = null)
		{
			//IL_0001: Unknown result type (might be due to invalid IL or missing references)
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0050: Unknown result type (might be due to invalid IL or missing references)
			((Transform)tf).localScale = Vector3.one;
			tf.anchorMin = new Vector2(a, b);
			tf.anchorMax = new Vector2(c, d);
			tf.offsetMin = new Vector2(e, f);
			tf.offsetMax = new Vector2(g, h);
			if (scale.HasValue)
			{
				((Transform)tf).localScale = scale.Value;
			}
		}

		private static void SetLayers(Transform rootTransform)
		{
			((Component)rootTransform).gameObject.layer = 5;
			for (int i = 0; i < rootTransform.childCount; i++)
			{
				SetLayers(rootTransform.GetChild(i));
			}
		}

		private static Sprite MakeSprite(string file, int border)
		{
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_002b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0048: Unknown result type (might be due to invalid IL or missing references)
			//IL_0054: Unknown result type (might be due to invalid IL or missing references)
			Texture2D val = ResourceUtils.GetEmbeddedResource(file).LoadTexture((TextureFormat)5);
			Vector2 val2 = default(Vector2);
			((Vector2)(ref val2))..ctor((float)((Texture)val).width, (float)((Texture)val).height);
			Rect val3 = default(Rect);
			((Rect)(ref val3))..ctor(Vector2.zero, val2);
			Vector4 val4 = default(Vector4);
			((Vector4)(ref val4))..ctor((float)border, (float)border, (float)border, (float)border);
			return Sprite.Create(val, val3, val2 / 2f, 100f, 0u, (SpriteMeshType)0, val4);
		}

		private static void OnSaveTypeChanged(object x, EventArgs y)
		{
			saveTypeChanging = true;
			ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
			eventLogger.Begin("SaveTypeChangedEvent", "");
			SaveTypeChangedEvent.SafeInvokeWithLogging(delegate(EventHandler<CharaTextureSaveTypeChangedEventArgs> handler)
			{
				handler(null, new CharaTextureSaveTypeChangedEventArgs(SaveType));
			}, "SaveTypeChangedEvent", eventLogger);
			eventLogger.End();
			saveTypeChanging = false;
		}

		private static void OnEnableLocalTextureSupportChanged()
		{
			OnSaveTypeChanged(EnableLocalTextureSupport, EventArgs.Empty);
		}

		private static void SetupUI()
		{
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			//IL_002c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0041: Unknown result type (might be due to invalid IL or missing references)
			//IL_0046: Unknown result type (might be due to invalid IL or missing references)
			//IL_0060: Unknown result type (might be due to invalid IL or missing references)
			//IL_0065: Unknown result type (might be due to invalid IL or missing references)
			//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
			//IL_010a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0122: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
			if (EnableLocalTextureSupport.Value)
			{
				bool isNewPanel;
				GameObject val = SetupUIPanel(out isNewPanel);
				Transform transform = val.transform;
				transform.localPosition += new Vector3(0f, val.GetComponent<RectTransform>().sizeDelta.y + 10f, 0f);
				bool isNewPanel2;
				GameObject val2 = SetupUIPanel(out isNewPanel2);
				RectTransform component = val2.GetComponent<RectTransform>();
				Vector2 sizeDelta = component.sizeDelta;
				CustomCheckWindow val3 = ((Component)Singleton<CustomBase>.Instance).GetComponentsInChildren<CustomCheckWindow>(true)[0];
				GameObject gameObject = ((Component)val3.checkInfo[2]).gameObject;
				val2.transform.SetParent(gameObject.transform);
				SetTfProps(component, 0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f);
				component.sizeDelta = sizeDelta;
				if (isNewPanel2)
				{
					val2.transform.localPosition = new Vector3(0f, (0f - sizeDelta.y) / 2f, 0f);
				}
				else
				{
					val2.transform.localPosition = new Vector3((0f - sizeDelta.x) / 2f, 0f, 0f);
				}
			}
		}

		private static GameObject SetupUIPanel(out bool isNewPanel)
		{
			//IL_014b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0155: Expected O, but got Unknown
			//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
			//IL_0206: Expected O, but got Unknown
			//IL_0240: Unknown result type (might be due to invalid IL or missing references)
			//IL_0335: Unknown result type (might be due to invalid IL or missing references)
			//IL_033f: Expected O, but got Unknown
			//IL_03a3: Unknown result type (might be due to invalid IL or missing references)
			//IL_03ad: Expected O, but got Unknown
			GameObject objCaptureTop = Singleton<CustomBase>.Instance.customCtrl.objCaptureTop;
			GameObject gameObject = ((Component)objCaptureTop.GetComponentInChildren<ToggleGroup>(true)).gameObject;
			string text = "Bundled Textures";
			string text2 = "Local Textures";
			string text3 = "Cards with local textures save storage space but cannot be shared.";
			GameObject localSave;
			TextMeshProUGUI fontSource;
			ToggleGroup tglGrp;
			if ((Object)(object)gameObject != (Object)null)
			{
				isNewPanel = false;
				localSave = Object.Instantiate<GameObject>(gameObject.gameObject, gameObject.transform.parent);
				((Object)localSave).name = "localSave";
				UI_ToggleGroupCtrl val = default(UI_ToggleGroupCtrl);
				if (localSave.TryGetComponent<UI_ToggleGroupCtrl>(ref val))
				{
					Object.DestroyImmediate((Object)(object)val);
				}
				((TMP_Text)((Component)localSave.transform.GetChild(0)).GetComponentInChildren<TextMeshProUGUI>()).text = text3;
				((TMP_Text)((Component)localSave.transform.GetChild(1)).GetComponentInChildren<TextMeshProUGUI>()).text = text;
				((TMP_Text)((Component)localSave.transform.GetChild(2)).GetComponentInChildren<TextMeshProUGUI>()).text = text2;
			}
			else
			{
				isNewPanel = true;
				fontSource = objCaptureTop.GetComponentsInChildren<TextMeshProUGUI>(true).FirstOrDefault((TextMeshProUGUI x) => (Object)(object)x != (Object)null);
				localSave = new GameObject("localSave", new Type[3]
				{
					typeof(RectTransform),
					typeof(ToggleGroup),
					typeof(Image)
				});
				localSave.transform.SetParent(objCaptureTop.transform);
				localSave.GetComponent<Image>().sprite = MakeSprite("local-frame.png", 12);
				localSave.GetComponent<Image>().type = (Type)1;
				SetTfProps(localSave.GetComponent<RectTransform>(), 0f, 1f, 0f, 1f, 1384f, -772f, 1688f, -632f);
				GameObject val2 = new GameObject("text", new Type[2]
				{
					typeof(RectTransform),
					typeof(TextMeshProUGUI)
				});
				val2.transform.SetParent(localSave.transform);
				TextMeshProUGUI val3 = SetupText(val2, text3, (TextAlignmentOptions)257);
				((Graphic)val3).color = new Color(1f, 0.3f, 0.3f);
				SetTfProps(val2.GetComponent<RectTransform>(), 0f, 1f, 1f, 1f, 8f, -136f, 0f, -88f);
				tglGrp = localSave.GetComponent<ToggleGroup>();
				tglGrp.RegisterToggle(CreateCheck("imgRbFace", text, -40f, -8f));
				tglGrp.RegisterToggle(CreateCheck("imgRbCard", text2, -80f, -48f));
				SetLayers(localSave.transform);
			}
			ToggleValidator toggleValidator = localSave.AddComponent<ToggleValidator>();
			Toggle tglBundled = ((Component)localSave.transform.GetChild(1)).GetComponent<Toggle>();
			tglBundled.isOn = SaveType == CharaTextureSaveType.Bundled;
			tglBundled.onValueChanged = new ToggleEvent();
			((UnityEvent<bool>)(object)tglBundled.onValueChanged).AddListener((UnityAction<bool>)delegate(bool x)
			{
				if (x && !saveTypeChanging)
				{
					SaveType = CharaTextureSaveType.Bundled;
				}
			});
			Toggle tglLocal = ((Component)localSave.transform.GetChild(2)).GetComponent<Toggle>();
			tglLocal.isOn = SaveType == CharaTextureSaveType.Local;
			tglLocal.onValueChanged = new ToggleEvent();
			((UnityEvent<bool>)(object)tglLocal.onValueChanged).AddListener((UnityAction<bool>)delegate(bool x)
			{
				if (x && !saveTypeChanging)
				{
					SaveType = CharaTextureSaveType.Local;
				}
			});
			toggleValidator.Register(tglBundled, tglLocal);
			SaveTypeChangedEvent = (EventHandler<CharaTextureSaveTypeChangedEventArgs>)Delegate.Combine(SaveTypeChangedEvent, (EventHandler<CharaTextureSaveTypeChangedEventArgs>)delegate(object x, CharaTextureSaveTypeChangedEventArgs y)
			{
				CharaTextureSaveType newSetting = y.NewSetting;
				if (newSetting == CharaTextureSaveType.Bundled && !tglBundled.isOn && ((Behaviour)tglBundled).isActiveAndEnabled)
				{
					tglBundled.isOn = true;
				}
				else if (newSetting == CharaTextureSaveType.Local && !tglLocal.isOn && ((Behaviour)tglLocal).isActiveAndEnabled)
				{
					tglLocal.isOn = true;
				}
			});
			return localSave;
			Toggle CreateCheck(string name, string checkName, float f, float h)
			{
				//IL_002e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0034: Expected O, but got Unknown
				//IL_0050: Unknown result type (might be due to invalid IL or missing references)
				//IL_0071: Unknown result type (might be due to invalid IL or missing references)
				//IL_007f: Unknown result type (might be due to invalid IL or missing references)
				//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
				//IL_00e7: Expected O, but got Unknown
				//IL_0175: Unknown result type (might be due to invalid IL or missing references)
				//IL_017b: Expected O, but got Unknown
				//IL_0209: Unknown result type (might be due to invalid IL or missing references)
				//IL_0210: Expected O, but got Unknown
				GameObject val4 = new GameObject(name, new Type[3]
				{
					typeof(RectTransform),
					typeof(Image),
					typeof(Toggle)
				});
				val4.transform.SetParent(localSave.transform);
				((Graphic)val4.GetComponent<Image>()).color = Color.clear;
				Toggle component = val4.GetComponent<Toggle>();
				component.group = tglGrp;
				Navigation navigation = default(Navigation);
				((Navigation)(ref navigation)).mode = (Mode)0;
				((Selectable)component).navigation = navigation;
				SetTfProps(val4.GetComponent<RectTransform>(), 0f, 1f, 1f, 1f, 8f, f, 0f, h);
				GameObject val5 = new GameObject("rb_back", new Type[2]
				{
					typeof(RectTransform),
					typeof(Image)
				});
				val5.transform.SetParent(((Component)val4.transform).transform);
				val5.GetComponent<Image>().sprite = MakeSprite("local-back.png", 0);
				SetTfProps(val5.GetComponent<RectTransform>(), 0f, 0f, 0f, 1f, 0f, 0f, 32f, 0f);
				GameObject val6 = new GameObject("rb_check", new Type[2]
				{
					typeof(RectTransform),
					typeof(Image)
				});
				val6.transform.SetParent(((Component)val5.transform).transform);
				val6.GetComponent<Image>().sprite = MakeSprite("local-check.png", 0);
				SetTfProps(val6.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 0f, 0f, 0f, 0f);
				GameObject val7 = new GameObject("text", new Type[2]
				{
					typeof(RectTransform),
					typeof(TextMeshProUGUI)
				});
				val7.transform.SetParent(val4.transform);
				SetupText(val7, checkName, (TextAlignmentOptions)513);
				SetTfProps(val7.GetComponent<RectTransform>(), 0f, 0f, 1f, 1f, 36f, 0f, 0f, 0f);
				component.graphic = (Graphic)(object)val6.GetComponent<Image>();
				return component;
			}
			TextMeshProUGUI SetupText(GameObject go, string content, TextAlignmentOptions alignment = (TextAlignmentOptions)513)
			{
				//IL_0044: Unknown result type (might be due to invalid IL or missing references)
				TextMeshProUGUI component = go.GetComponent<TextMeshProUGUI>();
				if ((Object)(object)fontSource != (Object)null)
				{
					((TMP_Text)component).font = ((TMP_Text)fontSource).font;
				}
				((TMP_Text)component).enableAutoSizing = true;
				((TMP_Text)component).fontSizeMin = 10f;
				((TMP_Text)component).fontSizeMax = 16f;
				((TMP_Text)component).alignment = alignment;
				((TMP_Text)component).text = content;
				return component;
			}
		}
	}
	/// <summary>
	/// Options for the type of texture saving that plugins should use in Maker.
	/// </summary>
	public enum CharaTextureSaveType
	{
		/// <summary>
		/// Textures should be bundled with the card.
		/// </summary>
		Bundled = 0,
		/// <summary>
		/// Textures should be saved separately from the card in a local folder.
		/// </summary>
		Local = 2
	}
	/// <summary>
	/// Specifies which parts of the character will be loaded when loading a card in character maker.
	/// (It's the toggles at the bottom of load window) Only includes stock toggles.
	/// </summary>
	public sealed class CharacterLoadFlags
	{
		public bool Clothes;

		public bool Face;

		public bool Hair;

		public bool Body;

		public bool Parameters;
	}
	/// <summary>
	/// Specifies which parts of the coordinate will be loaded when loading a clothing card in character maker.
	/// </summary>
	public sealed class CoordinateLoadFlags
	{
		public bool Clothes;

		public bool Accessories;
	}
	public sealed class ChaFileLoadedEventArgs : EventArgs
	{
		public string Filename { get; }

		public byte Sex { get; }

		public bool Face { get; }

		public bool Body { get; }

		public bool Hair { get; }

		public bool Parameter { get; }

		public bool Coordinate { get; }

		public ChaFileControl CharacterInstance { get; }

		/// <summary>
		/// Use this to get extended data on the character
		/// </summary>
		public ChaFile LoadedChaFile { get; }

		public ChaFileLoadedEventArgs(string filename, byte sex, bool face, bool body, bool hair, bool parameter, bool coordinate, ChaFileControl characterInstance, ChaFile loadedChaFile)
		{
			Filename = filename;
			Sex = sex;
			Face = face;
			Body = body;
			Hair = hair;
			Parameter = parameter;
			Coordinate = coordinate;
			CharacterInstance = characterInstance;
			LoadedChaFile = loadedChaFile;
		}
	}
	/// <summary>
	/// Event fired when character maker is starting and plugins are given an opportunity to register custom controls
	/// </summary>
	public class RegisterCustomControlsEvent : EventArgs
	{
		/// <summary>
		/// Add custom controls. If you want to use custom sub categories, register them by calling AddSubCategory.
		/// </summary>
		public T AddControl<T>(T control) where T : BaseGuiEntry
		{
			return MakerAPI.AddControl(control);
		}

		/// <summary>
		/// Add a control to the right sidebar in chara maker (the "Control Panel" where you set eye blinking, mouth expressions etc.)
		/// </summary>
		public T AddSidebarControl<T>(T control) where T : BaseGuiEntry, ISidebarControl
		{
			return MakerAPI.AddSidebarControl(control);
		}

		/// <summary>
		/// Add a toggle to the bottom of the "Load character" window that allows for partial loading of characters.
		/// </summary>
		public MakerLoadToggle AddLoadToggle(MakerLoadToggle toggle)
		{
			return MakerLoadToggle.AddLoadToggle(toggle);
		}

		/// <summary>
		/// Add a toggle to the bottom of the "Load coordinate/clothes" window that allows for partial loading of coordinate cards.
		/// </summary>
		public MakerCoordinateLoadToggle AddCoordinateLoadToggle(MakerCoordinateLoadToggle toggle)
		{
			return MakerCoordinateLoadToggle.AddLoadToggle(toggle);
		}
	}
	/// <summary>
	/// Event fired when character maker is starting and plugins are given an opportunity to register custom categories and controls
	/// </summary>
	public class RegisterSubCategoriesEvent : RegisterCustomControlsEvent
	{
		/// <summary>
		/// Add custom sub categories. They need to be added before maker starts loading,
		/// or in the RegisterCustomSubCategories event.
		/// </summary>
		public void AddSubCategory(MakerCategory category)
		{
			MakerAPI.AddSubCategory(category);
		}
	}
	/// <summary>
	/// Provides a way to add custom items to the in-game Character Maker, and gives useful methods for interfacing with the maker.
	/// </summary>
	public static class MakerAPI
	{
		private static class Hooks
		{
			private static bool _makerStarting;

			public static ChaFile InternalLastLoadedChaFile;

			public static int _modeSex;

			[HarmonyPrefix]
			[HarmonyPatch(typeof(UI_ToggleGroupCtrl), "Initialize")]
			public static void HBeforeToggleGroupStart(UI_ToggleGroupCtrl __instance)
			{
				Transform transform = ((Component)__instance).transform;
				if ((Object)(object)transform != (Object)null && (Object)(object)transform.parent != (Object)null && ((Object)transform.parent).name == "CvsMenuTree")
				{
					if (!_makerStarting)
					{
						InsideMaker = true;
						_makerStarting = true;
						OnRegisterCustomSubCategories();
						((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(OnMakerLoadingCo());
					}
					MakerInterfaceCreator.AddMissingSubCategories(__instance);
				}
			}

			private static IEnumerator OnMakerLoadingCo()
			{
				Stopwatch sw = Stopwatch.StartNew();
				yield return CoroutineUtils.WaitForEndOfFrame;
				long sw2 = sw.ElapsedMilliseconds;
				OnMakerStartedLoading();
				for (int i = 0; i < 3; i++)
				{
					yield return null;
				}
				long sw3 = sw.ElapsedMilliseconds - sw2;
				OnMakerBaseLoaded();
				yield return null;
				long num = sw.ElapsedMilliseconds - sw2 - sw3;
				OnCreateCustomControls();
				long sw4 = sw.ElapsedMilliseconds - sw2 - sw3 - num;
				for (int i = 0; i < 2; i++)
				{
					yield return null;
				}
				_makerStarting = false;
				OnMakerFinishedLoading();
				KoikatuAPI.Logger.LogDebug((object)$"Maker loaded in {sw.ElapsedMilliseconds}ms -> 1st frame:{sw2}ms; Maker base:{sw3}ms; Custom controls:{sw4}ms");
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(CustomScene), "Start")]
			public static void CustomScene_Start(CustomScene __instance)
			{
				InsideMaker = (Object)(object)Singleton<CustomBase>.Instance != (Object)null;
				_modeSex = (__instance.modeNew ? __instance.modeSex : ((ChaFile)__instance.chaFileCtrl).parameter.sex);
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(CustomScene), "OnDestroy")]
			public static void CustomScene_Destroy()
			{
				OnMakerExiting();
				InsideMaker = false;
				InternalLastLoadedChaFile = null;
				_modeSex = -1;
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(CustomCharaFile), "Initialize")]
			public static void CustomScenePrefix()
			{
				CharaListIsLoading = true;
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(CustomCharaFile), "Initialize")]
			public static void CustomScenePostfix()
			{
				CharaListIsLoading = false;
			}

			public static void ChaFileLoadFilePreHook(ChaFile __instance)
			{
				if (!CharaListIsLoading && InsideMaker && (object)Singleton<CustomBase>.Instance.defChaInfo != __instance)
				{
					InternalLastLoadedChaFile = __instance;
				}
				else
				{
					InternalLastLoadedChaFile = null;
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(ChaFileControl), "LoadFileLimited", new Type[]
			{
				typeof(string),
				typeof(byte),
				typeof(bool),
				typeof(bool),
				typeof(bool),
				typeof(bool),
				typeof(bool),
				typeof(bool)
			})]
			public static void ChaFileControl_LoadLimitedPostHook(string filename, byte sex, bool face, bool body, bool hair, bool parameter, bool coordinate, ChaFileControl __instance)
			{
				if (!CharaListIsLoading && InsideMaker)
				{
					OnChaFileLoaded(__instance, new ChaFileLoadedEventArgs(filename, sex, face, body, hair, parameter, coordinate, __instance, InternalLastLoadedChaFile), null);
				}
			}

			/// <summary>
			/// Keep Load button in maker character load list enabled if any of the extra toggles are enabled, but none of the stock ones are. 
			/// </summary>
			[HarmonyPrefix]
			[HarmonyPatch(/*Could not decode attribute arguments.*/)]
			public static void LoadButtonOverride(Selectable __instance, ref bool value)
			{
				if (!value)
				{
					if ((object)__instance == MakerLoadToggle.LoadButton)
					{
						value = MakerLoadToggle.AnyEnabled;
					}
					else if ((object)__instance == MakerCoordinateLoadToggle.LoadButton)
					{
						value = MakerCoordinateLoadToggle.AnyEnabled;
					}
				}
			}

			public static void Init()
			{
				//IL_009a: Unknown result type (might be due to invalid IL or missing references)
				//IL_00a8: Expected O, but got Unknown
				Harmony val = Harmony.CreateAndPatchAll(typeof(Hooks), (string)null);
				MethodInfo methodInfo = (from x in AccessTools.GetDeclaredMethods(typeof(ChaFile))
					where x.Name == "LoadFile" && x.GetParameters().Any((ParameterInfo p) => p.ParameterType == typeof(BinaryReader))
					orderby x.GetParameters().Length descending
					select x).First();
				KoikatuAPI.Logger.LogDebug((object)("Hooking " + GeneralExtensions.FullDescription((MethodBase)methodInfo)));
				val.Patch((MethodBase)methodInfo, new HarmonyMethod(typeof(Hooks), "ChaFileLoadFilePreHook", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			}
		}

		private static bool _insideMaker;

		private static bool _makerLoaded;

		private static GameObject ccwGo;

		/// <summary>
		/// Use to avoid unnecessary processing cards when they are loaded to the character list.
		/// For example, don't load extended data for these characters since it's never used.
		/// </summary>
		public static bool CharaListIsLoading { get; private set; }

		/// <summary>
		/// ChaFile of the character currently opened in maker. Do not use to save extended data, or it will be lost when saving the card.
		/// Use ChaFile from <code>ExtendedSave.CardBeingSaved</code> event to save extended data instead.
		/// </summary>
		public static ChaFile LastLoadedChaFile
		{
			get
			{
				if (!InsideMaker)
				{
					return null;
				}
				object obj = Hooks.InternalLastLoadedChaFile;
				if (obj == null)
				{
					ChaControl characterControl = GetCharacterControl();
					if (characterControl == null)
					{
						return null;
					}
					obj = ((ChaInfo)characterControl).chaFile;
				}
				return (ChaFile)obj;
			}
		}

		/// <summary>
		/// The maker scene is currently loaded. It might still be loading!
		/// </summary>
		public static bool InsideMaker
		{
			get
			{
				return _insideMaker;
			}
			private set
			{
				if (_insideMaker != value)
				{
					_insideMaker = value;
					MakerAPI.InsideMakerChanged.SafeInvoke(delegate(EventHandler handler)
					{
						handler(KoikatuAPI.Instance, EventArgs.Empty);
					});
				}
				if (!_insideMaker)
				{
					_makerLoaded = false;
				}
			}
		}

		/// <summary>
		/// Maker is fully loaded and running
		/// </summary>
		public static bool InsideAndLoaded
		{
			get
			{
				if (InsideMaker)
				{
					return _makerLoaded;
				}
				return false;
			}
		}

		/// <summary>
		/// This event is fired every time the character maker is being loaded, near the very beginning.
		/// This is the only chance to add custom sub categories. Custom controls can be added now on later in <see cref="E:KKAPI.Maker.MakerAPI.MakerBaseLoaded" />.
		/// Warning: All custom subcategories and custom controls are cleared on maker exit and need to be re-added on next maker start.
		/// It's recommended to completely clear your GUI state in <see cref="E:KKAPI.Maker.MakerAPI.MakerExiting" /> in preparation for loading into maker again.
		/// </summary>
		public static event EventHandler<RegisterSubCategoriesEvent> RegisterCustomSubCategories;

		/// <summary>
		/// Early in the process of maker loading. Most game components are initialized and had their Start methods ran.
		/// Warning: Some components and objects might not be loaded or initialized yet, especially if they are mods.
		/// Warning: All custom subcategories and custom controls are cleared on maker exit and need to be re-added on next maker
		/// start.
		/// </summary>
		public static event EventHandler<RegisterCustomControlsEvent> MakerStartedLoading;

		/// <summary>
		/// Maker is fully loaded. Use to load mods that rely on something that is loaded late, else use MakerStartedLoading.
		/// This is the last chance to add custom controls!
		/// Warning: All custom subcategories and custom controls are cleared on maker exit and need to be re-added on next maker
		/// start.
		/// </summary>
		public static event EventHandler<RegisterCustomControlsEvent> MakerBaseLoaded;

		/// <summary>
		/// Maker is fully loaded and the user has control.
		/// Warning: Avoid loading mods or doing anything heavy in this event.
		/// </summary>
		public static event EventHandler MakerFinishedLoading;

		/// <summary>
		/// Fired after the user exits the maker. Use this to clean up any references and resources.
		/// You want to return to the state you were in before maker was loaded.
		/// </summary>
		public static event EventHandler MakerExiting;

		/// <summary>
		/// Fired when the current ChaFile in maker is being changed by loading other cards or coordinates.
		/// This event is only fired when inside the character maker.
		///
		/// You might need to wait for the next frame with <see cref="M:UnityEngine.MonoBehaviour.StartCoroutine(System.Collections.IEnumerator)" /> before handling this.
		/// </summary>
		[Obsolete("Use ReloadCustomInterface instead")]
		public static event EventHandler<ChaFileLoadedEventArgs> ChaFileLoaded;

		/// <summary>
		/// Fired after character or coordinate is loaded in maker, after all controllers had their events fired.
		/// This event is only fired when inside the character maker. Use this to update values of custom controls.
		/// EventArgs can be either <see cref="T:KKAPI.Chara.CharaReloadEventArgs" /> or <see cref="T:KKAPI.Chara.CoordinateEventArgs" /> depending on why the reload happened.
		/// </summary>
		public static event EventHandler ReloadCustomInterface;

		/// <summary>
		/// Fired when the visbility state of accessory controls, added by <see cref="M:KKAPI.Maker.MakerAPI.AddAccessoryWindowControl``1(``0)" />, should change state if not managed automatically by the api.
		/// </summary>
		public static event EventHandler<AccessoryContolVisibilityArgs> AccessoryContolVisibility;

		/// <summary>
		/// Firen whenever <see cref="P:KKAPI.Maker.MakerAPI.InsideMaker" /> changes. This is the earliest event fired when user starts the character maker.
		/// </summary>
		public static event EventHandler InsideMakerChanged;

		/// <summary>
		/// Add custom controls. If you want to use custom sub categories, register them by calling AddSubCategory.
		/// </summary>
		public static T AddControl<T>(T control) where T : BaseGuiEntry
		{
			if (control == null)
			{
				throw new ArgumentNullException("control");
			}
			control.ThrowIfDisposed("control");
			MakerInterfaceCreator.AddControl(control);
			return control;
		}

		/// <summary>
		/// Add custom sub categories. They need to be added before maker starts loading,
		/// or in the <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" /> event.
		/// </summary>
		internal static void AddSubCategory(MakerCategory category)
		{
			if (category == null)
			{
				throw new ArgumentNullException("category");
			}
			MakerInterfaceCreator.AddSubCategory(category);
		}

		/// <summary>
		/// Add a control to the right sidebar in chara maker (the "Control Panel" where you set eye blinking, mouth expressions etc.)
		/// </summary>
		public static T AddSidebarControl<T>(T control) where T : BaseGuiEntry, ISidebarControl
		{
			if (control == null)
			{
				throw new ArgumentNullException("control");
			}
			control.ThrowIfDisposed("control");
			MakerInterfaceCreator.AddSidebarControl(control);
			return control;
		}

		/// <summary>
		/// Add a control to the accessory selection and settings window.
		/// For editable controls that depend on the selected accessory use <see cref="M:KKAPI.Maker.MakerAPI.AddEditableAccessoryWindowControl``2(``0)" />.
		/// </summary>
		public static T AddAccessoryWindowControl<T>(T control) where T : BaseGuiEntry
		{
			if (control == null)
			{
				throw new ArgumentNullException("control");
			}
			control.ThrowIfDisposed("control");
			MakerInterfaceCreator.AddAccessoryWindowControl(control);
			return control;
		}

		/// <summary>
		/// Add a control to the accessory selection and settings window.
		/// For editable controls that depend on the selected accessory use <see cref="M:KKAPI.Maker.MakerAPI.AddEditableAccessoryWindowControl``2(``0)" />.
		/// To have API control visibility automatically set automate_visible to true.
		/// </summary>
		public static T AddAccessoryWindowControl<T>(T control, bool automate_visible) where T : BaseGuiEntry
		{
			if (control == null)
			{
				throw new ArgumentNullException("control");
			}
			control.ThrowIfDisposed("control");
			MakerInterfaceCreator.AddAccessoryWindowControl(control, automate_visible);
			return control;
		}

		/// <summary>
		/// Add a control to the accessory selection and settings window. The control is wrapped to properly respond to changes in selected accessory slot (has unique values for each slot).
		/// </summary>
		public static AccessoryControlWrapper<T, TVal> AddEditableAccessoryWindowControl<T, TVal>(T control) where T : BaseEditableGuiEntry<TVal>
		{
			if (control == null)
			{
				throw new ArgumentNullException("control");
			}
			control.ThrowIfDisposed("control");
			MakerInterfaceCreator.AddAccessoryWindowControl(control);
			return new AccessoryControlWrapper<T, TVal>(control);
		}

		/// <summary>
		/// Add a control to the accessory selection and settings window. The control is wrapped to properly respond to changes in selected accessory slot (has unique values for each slot).
		/// To have API control visibility automatically set automate_visible to true.
		/// </summary>
		public static AccessoryControlWrapper<T, TVal> AddEditableAccessoryWindowControl<T, TVal>(T control, bool automate_visible) where T : BaseEditableGuiEntry<TVal>
		{
			if (control == null)
			{
				throw new ArgumentNullException("control");
			}
			control.ThrowIfDisposed("control");
			MakerInterfaceCreator.AddAccessoryWindowControl(control, automate_visible);
			return new AccessoryControlWrapper<T, TVal>(control);
		}

		/// <summary>
		/// 0 is male, 1 is female
		/// </summary>
		public static int GetMakerSex()
		{
			return Hooks._modeSex;
		}

		/// <summary>
		/// Returns current maker logic instance.
		/// Same as <see cref="P:Singleton`1.Instance" />
		/// </summary>
		public static CustomBase GetMakerBase()
		{
			return Singleton<CustomBase>.Instance;
		}

		/// <summary>
		/// Get the ChaControl of the character serving as a preview in character maker.
		/// Outside of character maker and early on in maker load process this returns null.
		/// </summary>
		public static ChaControl GetCharacterControl()
		{
			if (!InsideMaker)
			{
				return null;
			}
			return GetMakerBase()?.chaCtrl;
		}

		/// <summary>
		/// Check if the maker was loaded from within classroom select screen in main game
		/// </summary>
		[Obsolete("Not implemented, always false")]
		public static bool IsInsideClassMaker()
		{
			return false;
		}

		/// <summary>
		/// Currently selected maker coordinate
		/// </summary>
		public static CoordinateType GetCurrentCoordinateType()
		{
			return (CoordinateType)((ChaInfo)GetMakerBase().chaCtrl).fileStatus.coordinateType;
		}

		private static void OnRegisterCustomSubCategories()
		{
			MakerInterfaceCreator.InitializeMaker();
			RegisterSubCategoriesEvent args = new RegisterSubCategoriesEvent();
			MakerAPI.RegisterCustomSubCategories.SafeInvoke(delegate(EventHandler<RegisterSubCategoriesEvent> handler)
			{
				handler(KoikatuAPI.Instance, args);
			});
		}

		private static void OnMakerStartedLoading()
		{
			RegisterCustomControlsEvent args = new RegisterCustomControlsEvent();
			MakerAPI.MakerStartedLoading.SafeInvoke(delegate(EventHandler<RegisterCustomControlsEvent> handler)
			{
				handler(KoikatuAPI.Instance, args);
			});
		}

		private static void OnMakerFinishedLoading()
		{
			MakerAPI.MakerFinishedLoading.SafeInvoke(delegate(EventHandler handler)
			{
				handler(KoikatuAPI.Instance, EventArgs.Empty);
			});
			AccessoriesApi.AutomaticControlVisibility();
			_makerLoaded = true;
		}

		private static void OnMakerBaseLoaded()
		{
			RegisterCustomControlsEvent args = new RegisterCustomControlsEvent();
			MakerAPI.MakerBaseLoaded.SafeInvoke(delegate(EventHandler<RegisterCustomControlsEvent> handler)
			{
				handler(KoikatuAPI.Instance, args);
			});
			MakerInterfaceCreator.InitializeGuiEntries();
		}

		private static void OnCreateCustomControls()
		{
			ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
			eventLogger.Begin("OnCreateCustomControls", null);
			eventLogger.PluginStart();
			MakerInterfaceCreator.CreateCustomControls();
			eventLogger.PluginEnd("MakerInterfaceCreator.CreateCustomControls");
			OnChaFileLoaded(KoikatuAPI.Instance, new ChaFileLoadedEventArgs(null, (byte)GetMakerSex(), face: true, body: true, hair: true, parameter: true, coordinate: true, ((ChaInfo)GetCharacterControl()).chaFile, LastLoadedChaFile), eventLogger);
			OnReloadInterface(KoikatuAPI.Instance, new CharaReloadEventArgs(GetCharacterControl()), eventLogger);
			eventLogger.End();
		}

		private static void OnMakerExiting()
		{
			MakerAPI.MakerExiting.SafeInvoke(delegate(EventHandler handler)
			{
				handler(KoikatuAPI.Instance, EventArgs.Empty);
			});
			MakerInterfaceCreator.RemoveCustomControls();
		}

		private static void OnChaFileLoaded(object sender, ChaFileLoadedEventArgs args, ApiEventExecutionLogger eventLogger)
		{
			MakerAPI.ChaFileLoaded.SafeInvokeWithLogging(delegate(EventHandler<ChaFileLoadedEventArgs> handler)
			{
				handler(sender, args);
			}, "ChaFileLoaded", eventLogger);
		}

		internal static void OnReloadInterface(object sender, EventArgs args, ApiEventExecutionLogger eventLogger)
		{
			MakerAPI.ReloadCustomInterface.SafeInvokeWithLogging(delegate(EventHandler handler)
			{
				handler(sender, args);
			}, "ReloadCustomInterface", eventLogger);
			AccessoriesApi.AutomaticControlVisibility();
		}

		internal static void OnVisibilityTrigger(AccessoryContolVisibilityArgs args)
		{
			MakerAPI.AccessoryContolVisibility.SafeInvoke(delegate(EventHandler<AccessoryContolVisibilityArgs> handler)
			{
				handler(KoikatuAPI.Instance, args);
			});
		}

		/// <summary>
		/// Get values of the default partial load checkboxes present at the bottom of the 
		/// character load window (load face, body, hair, parameters, clothes).
		/// Returns null if the values could not be collected (safe to assume it's the same as being enabled).
		/// </summary>
		public static CharacterLoadFlags GetCharacterLoadFlags()
		{
			if (!InsideAndLoaded)
			{
				return null;
			}
			return MakerInterfaceCreator.GetCharacterLoadFlags();
		}

		/// <summary>
		/// Get which parts of the coordinate will be loaded when loading a clothing card in character maker.
		/// Returns null if the values could not be collected (safe to assume it's the same as being enabled).
		/// </summary>
		public static CoordinateLoadFlags GetCoordinateLoadFlags()
		{
			if (!InsideAndLoaded)
			{
				return null;
			}
			return MakerInterfaceCreator.GetCoordinateLoadFlags();
		}

		internal static void Init(bool insideStudio)
		{
			if (!insideStudio)
			{
				Hooks.Init();
			}
		}

		/// <summary>
		/// Check if maker interface is currently visible and not obscured by settings screen or other things.
		/// Useful for knowing when to display OnGui mod windows in maker.
		/// </summary>
		public static bool IsInterfaceVisible()
		{
			if (!InsideMaker)
			{
				return false;
			}
			CustomBase makerBase = GetMakerBase();
			if ((Object)(object)makerBase == (Object)null || (Object)(object)makerBase.chaCtrl == (Object)null)
			{
				return false;
			}
			if (SceneApi.GetIsNowLoadingFade())
			{
				return false;
			}
			if (makerBase.customCtrl.hideFrontUI)
			{
				return false;
			}
			string addSceneName = SceneApi.GetAddSceneName();
			if ((!string.IsNullOrEmpty(addSceneName) && addSceneName != "CustomScene") || SceneApi.GetIsOverlap())
			{
				return false;
			}
			if (!Object.op_Implicit((Object)(object)ccwGo))
			{
				CustomChangeSystemMenu obj = Object.FindObjectOfType<CustomChangeSystemMenu>();
				ccwGo = ((obj != null) ? ((Component)obj.checkWindow).gameObject : null);
			}
			else if (ccwGo.activeSelf)
			{
				return false;
			}
			return true;
		}
	}
	/// <summary>
	/// Specifies a category inside character maker.
	/// </summary>
	public sealed class MakerCategory
	{
		/// <summary>
		/// Main category gameObject name. Main categories are the square buttons at the top-left edge of the screen.
		/// They contain multiple subcategories (tabs on the left edge of the screen).
		/// </summary>
		public string CategoryName { get; }

		/// <summary>
		/// Sub category gameObject name. Sub categories are the named tabs on the left edge of the screen.
		/// They contain the actual controls (inside the window on the right of the tabs).
		/// </summary>
		public string SubCategoryName { get; }

		/// <summary>
		/// Numeric position of the subcategory.
		/// When making new subcategories you can set this value to be in-between stock subcategories.
		/// </summary>
		public int Position { get; }

		/// <summary>
		/// The text displayed on the subcategory tab on the left edge of the screen.
		/// </summary>
		public string DisplayName { get; }

		private bool Equals(MakerCategory other)
		{
			if (string.Equals(CategoryName, other.CategoryName))
			{
				return string.Equals(SubCategoryName, other.SubCategoryName);
			}
			return false;
		}

		/// <inheritdoc />
		public override bool Equals(object obj)
		{
			if (obj == null)
			{
				return false;
			}
			if (this == obj)
			{
				return true;
			}
			if (obj is MakerCategory other)
			{
				return Equals(other);
			}
			return false;
		}

		/// <inheritdoc />
		public override int GetHashCode()
		{
			return (((CategoryName != null) ? CategoryName.GetHashCode() : 0) * 397) ^ ((SubCategoryName != null) ? SubCategoryName.GetHashCode() : 0);
		}

		/// <summary>
		/// Make a new custom subcategory. 
		/// </summary>
		public MakerCategory(string categoryName, string subCategoryName, int position = int.MaxValue, string displayName = null)
		{
			CategoryName = categoryName;
			SubCategoryName = subCategoryName;
			Position = position;
			DisplayName = displayName;
		}

		/// <summary>
		/// Get combined name for logging etc.
		/// </summary>
		public override string ToString()
		{
			return CategoryName + " / " + SubCategoryName;
		}
	}
	/// <summary>
	/// Collection of methods useful for interfacing with character accessories. Has methods both for chara maker and
	/// everywhere else.
	/// Abstracts away MoreAccessories so you don't have to worry if it's installed or not.
	/// </summary>
	public static class AccessoriesApi
	{
		private static class Hooks
		{
			[HarmonyPostfix]
			[HarmonyPatch(typeof(CustomAcsSelectKind), "ChangeSlot")]
			public static void ChangeSlotPostfix(CustomAcsSelectKind __instance, int _no)
			{
				if ((Object)(object)CustomAcs != (Object)null)
				{
					OnSelectedMakerSlotChanged(__instance, _no);
				}
			}

			[HarmonyBefore(new string[] { "com.joan6694.kkplugins.moreaccessories" })]
			[HarmonyPrefix]
			[HarmonyPatch(typeof(CvsAccessory), "UpdateSelectAccessoryKind")]
			public static void UpdateSelectAccessoryKindPrefix(CvsAccessory __instance, int index, ref bool __state)
			{
				__state = __instance.accessory.parts[__instance.nSlotNo].id != index;
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(CvsAccessory), "UpdateSelectAccessoryKind")]
			public static void UpdateSelectAccessoryKindPostfix(CvsAccessory __instance, ref bool __state)
			{
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				//IL_0010: Expected I4, but got Unknown
				if (__state)
				{
					OnAccessoryKindChanged(__instance, (int)__instance.slotNo);
				}
				AutomaticControlVisibility();
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(CvsAccessory), "UpdateSelectAccessoryType")]
			public static void UpdateSelectAccessoryTypePrefix(CvsAccessory __instance, int index, ref bool __state)
			{
				__state = __instance.accessory.parts[__instance.nSlotNo].type - 120 != index;
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(CvsAccessory), "UpdateSelectAccessoryType")]
			public static void UpdateSelectAccessoryTypePostfix(CvsAccessory __instance, ref bool __state)
			{
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				//IL_0010: Expected I4, but got Unknown
				if (__state)
				{
					OnAccessoryKindChanged(__instance, (int)__instance.slotNo);
				}
				AutomaticControlVisibility();
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(CvsAccessoryCopy), "CopyAcs")]
			public static void CopyCopyAcsPostfix(CvsAccessoryCopy __instance)
			{
				OnCopyAcs(__instance);
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(ChaControl), "ChangeCoordinateType", new Type[]
			{
				typeof(CoordinateType),
				typeof(bool)
			})]
			public static void ChangeCoordinateTypePostfix()
			{
				AutomaticControlVisibility();
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(CvsAccessoryChange), "CopyAcs")]
			public static void ChangeCopyAcsPostfix(CvsAccessoryChange __instance)
			{
				OnChangeAcs(__instance, __instance.selSrc, __instance.selDst);
			}

			[HarmonyPostfix]
			[HarmonyPriority(800)]
			[HarmonyPatch(typeof(CustomAcsChangeSlot), "Start")]
			private static void CustomAcsChangeSlotPostfix(CustomAcsChangeSlot __instance)
			{
				CustomAcs = __instance;
			}
		}

		private static Object _moreAccessoriesInstance;

		private static Type _moreAccessoriesType;

		private static CanvasGroup _accessorySlotCanvasGroup;

		internal static CustomAcsChangeSlot CustomAcs { get; private set; }

		/// <summary>
		/// Returns true if the accessory tab in maker is currently selected.
		/// If you want to know if the user can actually see the tab on the screen check <see cref="M:KKAPI.Maker.MakerAPI.IsInterfaceVisible" />.
		/// </summary>
		public static bool AccessoryCanvasVisible
		{
			get
			{
				if ((Object)(object)_accessorySlotCanvasGroup != (Object)null)
				{
					return _accessorySlotCanvasGroup.alpha.Equals(1f);
				}
				return false;
			}
		}

		/// <summary>
		/// True if the MoreAccessories mod is installed.
		/// Avoid relying on this and instead use other methods in this class since they will handle this for you.
		/// </summary>
		public static bool MoreAccessoriesInstalled => _moreAccessoriesType != null;

		/// <summary>
		/// Get the index of the currently selected accessory slot under Accessories group in Chara Maker.
		/// If none are selected or chara maker is not opened, returns -1. 0-indexed.
		/// Use <see cref="E:KKAPI.Maker.AccessoriesApi.SelectedMakerAccSlotChanged" /> to get notified when the selected slot changes.
		/// </summary>
		public static int SelectedMakerAccSlot { get; private set; } = -1;

		/// <summary>
		/// Fires whenever the index of the currently selected accessory slot under Accessories group in Chara Maker is changed.
		/// This happens when user click on another slot.
		/// </summary>
		public static event EventHandler<AccessorySlotEventArgs> SelectedMakerAccSlotChanged;

		/// <summary>
		/// A new slot was added by MoreAccessories. Adding 10 slots triggers this 10 times.
		/// </summary>
		public static event EventHandler<AccessorySlotEventArgs> MakerAccSlotAdded;

		/// <summary>
		/// Fires when user selects a different accessory in the accessory window.
		/// </summary>
		public static event EventHandler<AccessorySlotEventArgs> AccessoryKindChanged;

		/// <summary>
		/// Fires after user copies accessories between coordinates by using the Copy window.
		/// </summary>
		public static event EventHandler<AccessoryCopyEventArgs> AccessoriesCopied;

		/// <summary>
		/// Fires after user copies an accessory within a single coordinate by using the Transfer window.
		/// </summary>
		public static event EventHandler<AccessoryTransferEventArgs> AccessoryTransferred;

		public static GameObject[] GetAccessoryObjects(this ChaControl character)
		{
			if ((Object)(object)character == (Object)null)
			{
				throw new ArgumentNullException("character");
			}
			return ((ChaInfo)character).objAccessory;
		}

		public static GameObject GetAccessoryObject(this ChaControl character, int index)
		{
			if ((Object)(object)character == (Object)null)
			{
				throw new ArgumentNullException("character");
			}
			ChaAccessoryComponent accessory = character.GetAccessory(index);
			if (accessory == null)
			{
				return null;
			}
			return ((Component)accessory).gameObject;
		}

		/// <summary>
		/// Get count of the UI entries for accessories (accessory slots).
		/// Returns 0 outside of chara maker.
		/// </summary>
		public static int GetMakerAccessoryCount()
		{
			return GetCvsAccessoryCount();
		}

		/// <summary>
		/// Get the root gameobject of the maker UI page for the specified accessory.
		/// Returns null if the page doesn't exist or can't be accessed (e.g. when outside maker).
		/// </summary>
		/// <param name="index">Index of the accessory to get the UI for. Use -1 to get the currently opened accessory page</param>
		public static GameObject GetMakerAccessoryPageObject(int index = -1)
		{
			if (index < 0)
			{
				index = SelectedMakerAccSlot;
			}
			CvsAccessory cvsAccessory = GetCvsAccessory(index);
			if (cvsAccessory == null)
			{
				return null;
			}
			return ((Component)cvsAccessory).gameObject;
		}

		/// <summary>
		/// Get the character that owns this accessory
		/// </summary>
		public static ChaControl GetOwningCharacter(GameObject accessoryRootObject)
		{
			if ((Object)(object)accessoryRootObject == (Object)null)
			{
				throw new ArgumentNullException("accessoryRootObject");
			}
			return accessoryRootObject.GetComponentInParent<ChaControl>();
		}

		public static int GetAccessoryIndex(this ChaControl character, GameObject accessoryRootObject)
		{
			if ((Object)(object)character == (Object)null)
			{
				throw new ArgumentNullException("character");
			}
			if ((Object)(object)accessoryRootObject == (Object)null)
			{
				throw new ArgumentNullException("accessoryRootObject");
			}
			ChaAccessoryComponent component = accessoryRootObject.GetComponent<ChaAccessoryComponent>();
			if ((Object)(object)component == (Object)null)
			{
				return -1;
			}
			return Array.IndexOf(((ChaInfo)character).cusAcsCmp, component);
		}

		[Obsolete]
		public static ChaAccessoryComponent GetAccessory(this ChaControl character, int accessoryIndex)
		{
			if (accessoryIndex < 0 || accessoryIndex >= ((ChaInfo)character).cusAcsCmp.Length)
			{
				return null;
			}
			return ((ChaInfo)character).cusAcsCmp[accessoryIndex];
		}

		[Obsolete]
		public static int GetAccessoryIndex(this ChaAccessoryComponent accessoryComponent)
		{
			ChaControl owningChaControl = accessoryComponent.GetOwningChaControl();
			return Array.IndexOf(((ChaInfo)owningChaControl).cusAcsCmp, accessoryComponent);
		}

		/// <summary>
		/// Get accessory UI entry in maker.
		/// Only works inside chara maker.
		/// </summary>
		[Obsolete]
		public static CvsAccessory GetCvsAccessory(int index)
		{
			if ((Object)(object)CustomAcs == (Object)null)
			{
				throw new InvalidOperationException("Can only call GetCvsAccessory when inside Chara Maker");
			}
			return CustomAcs.cvsAccessory[index];
		}

		/// <summary>
		/// Get accessory PartsInfo entry in maker.
		/// Only works inside chara maker.
		/// </summary>
		[Obsolete]
		public static PartsInfo GetPartsInfo(int index)
		{
			//IL_0048: Unknown result type (might be due to invalid IL or missing references)
			//IL_004e: Expected O, but got Unknown
			if (!Singleton<CustomBase>.IsInstance())
			{
				throw new InvalidOperationException("Can only call GetPartsInfo when inside Chara Maker");
			}
			ChaControl chaCtrl = Singleton<CustomBase>.instance.chaCtrl;
			if ((Object)(object)chaCtrl == (Object)null)
			{
				throw new InvalidOperationException("Chara Maker Not Ready");
			}
			PartsInfo[] parts = chaCtrl.nowCoordinate.accessory.parts;
			if (parts.Length <= index)
			{
				return new PartsInfo();
			}
			return parts[index];
		}

		/// <summary>
		/// Get count of the UI entries for accessories (accessory slots).
		/// Returns 0 outside of chara maker.
		/// </summary>
		[Obsolete]
		public static int GetCvsAccessoryCount()
		{
			if ((Object)(object)CustomAcs == (Object)null)
			{
				return 0;
			}
			return CustomAcs.cvsAccessory.Length;
		}

		[Obsolete]
		public static ChaControl GetOwningChaControl(this ChaAccessoryComponent accessoryComponent)
		{
			return ((Component)accessoryComponent).GetComponentInParent<ChaControl>();
		}

		internal static void Init()
		{
			DetectMoreAccessories();
			Harmony.CreateAndPatchAll(typeof(Hooks), (string)null);
			MakerAPI.InsideMakerChanged += MakerAPI_InsideMakerChanged;
			MakerAPI.MakerFinishedLoading += delegate(object sender, EventArgs args)
			{
				OnSelectedMakerSlotChanged(sender, 0);
			};
		}

		private static void DetectMoreAccessories()
		{
			//IL_0034: Unknown result type (might be due to invalid IL or missing references)
			try
			{
				_moreAccessoriesType = Type.GetType("MoreAccessoriesKOI.MoreAccessories, MoreAccessories, Version=1.0.0.0, Culture=neutral, PublicKeyToken=null", throwOnError: true);
				if (!(_moreAccessoriesType != null))
				{
					return;
				}
				_moreAccessoriesInstance = Object.FindObjectOfType(_moreAccessoriesType);
				Version version = ((BaseUnityPlugin)_moreAccessoriesInstance).Info.Metadata.Version;
				Version version2 = new Version(2, 0, 6);
				if (version >= version2)
				{
					EventInfo eventInfo = _moreAccessoriesType.GetEvent("onCharaMakerSlotAdded", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
					if (eventInfo != null)
					{
						eventInfo.AddEventHandler(_moreAccessoriesInstance, (Action<int, Transform>)delegate(int i, Transform transform)
						{
							OnMakerAccSlotAdded(_moreAccessoriesInstance, i, transform);
						});
						return;
					}
				}
				_moreAccessoriesType = null;
				KoikatuAPI.Logger.Log((LogLevel)12, (object)$"WARNING: MoreAccesories is outdated! Some features won't work until you update to v{version2} or later (Current verion: v{version}).");
			}
			catch (Exception ex)
			{
				_moreAccessoriesType = null;
				KoikatuAPI.Logger.LogWarning((object)"Failed to detect MoreAccessories!");
				KoikatuAPI.Logger.LogDebug((object)ex);
			}
		}

		private static void MakerAPI_InsideMakerChanged(object sender, EventArgs e)
		{
			if (MakerAPI.InsideMaker)
			{
				CustomAcsChangeSlot val = Object.FindObjectOfType<CustomAcsChangeSlot>();
				_accessorySlotCanvasGroup = ((Component)val).GetComponent<CanvasGroup>();
			}
			else
			{
				_accessorySlotCanvasGroup = null;
				SelectedMakerAccSlot = -1;
			}
		}

		private static void OnSelectedMakerSlotChanged(object source, int newSlotIndex)
		{
			if (newSlotIndex == SelectedMakerAccSlot)
			{
				return;
			}
			SelectedMakerAccSlot = newSlotIndex;
			AccessorySlotEventArgs args = new AccessorySlotEventArgs(newSlotIndex);
			if (KoikatuAPI.EnableDebugLogging)
			{
				KoikatuAPI.Logger.LogMessage((object)("SelectedMakerAccSlotChanged - slot:" + newSlotIndex));
				ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
				eventLogger.Begin("OnSelectedMakerSlotChanged", newSlotIndex.ToString());
				AccessoriesApi.SelectedMakerAccSlotChanged.SafeInvokeWithLogging(delegate(EventHandler<AccessorySlotEventArgs> handler)
				{
					handler(source, args);
				}, "SelectedMakerAccSlotChanged", eventLogger);
				eventLogger.End();
			}
			else
			{
				AccessoriesApi.SelectedMakerAccSlotChanged.SafeInvoke(delegate(EventHandler<AccessorySlotEventArgs> handler)
				{
					handler(source, args);
				});
			}
			AutomaticControlVisibility();
		}

		private static void OnMakerAccSlotAdded(object source, int newSlotIndex, Transform newSlotTransform)
		{
			if (KoikatuAPI.EnableDebugLogging)
			{
				KoikatuAPI.Logger.LogMessage((object)("MakerAccSlotAdded - slot:" + newSlotIndex));
			}
			ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
			eventLogger.Begin("OnMakerAccSlotAdded", newSlotIndex.ToString());
			eventLogger.PluginStart();
			MakerInterfaceCreator.OnMakerAccSlotAdded(newSlotTransform);
			eventLogger.PluginEnd("MakerInterfaceCreator.OnMakerAccSlotAdded");
			AccessorySlotEventArgs args = new AccessorySlotEventArgs(newSlotIndex);
			AccessoriesApi.MakerAccSlotAdded.SafeInvokeWithLogging(delegate(EventHandler<AccessorySlotEventArgs> handler)
			{
				handler(source, args);
			}, "MakerAccSlotAdded", eventLogger);
			eventLogger.End();
		}

		private static void OnAccessoryKindChanged(object source, int slotNo)
		{
			AccessorySlotEventArgs args = new AccessorySlotEventArgs(slotNo);
			if (KoikatuAPI.EnableDebugLogging)
			{
				KoikatuAPI.Logger.LogMessage((object)("AccessoryKindChanged - slot:" + slotNo));
				ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
				eventLogger.Begin("OnAccessoryKindChanged", slotNo.ToString());
				AccessoriesApi.AccessoryKindChanged.SafeInvokeWithLogging(delegate(EventHandler<AccessorySlotEventArgs> handler)
				{
					handler(source, args);
				}, "AccessoryKindChanged", eventLogger);
				eventLogger.End();
			}
			else
			{
				AccessoriesApi.AccessoryKindChanged.SafeInvoke(delegate(EventHandler<AccessorySlotEventArgs> handler)
				{
					handler(source, args);
				});
			}
		}

		private static void OnCopyAcs(CvsAccessoryCopy instance)
		{
			//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
			if (AccessoriesApi.AccessoriesCopied == null && !KoikatuAPI.EnableDebugLogging)
			{
				return;
			}
			try
			{
				Toggle[] tglKind = instance.tglKind;
				List<int> list = new List<int>();
				for (int i = 0; i < tglKind.Length; i++)
				{
					if (tglKind[i].isOn)
					{
						list.Add(i);
					}
				}
				TMP_Dropdown[] ddCoordeType = instance.ddCoordeType;
				AccessoryCopyEventArgs args = new AccessoryCopyEventArgs(list, (CoordinateType)ddCoordeType[1].value, (CoordinateType)ddCoordeType[0].value);
				if (KoikatuAPI.EnableDebugLogging)
				{
					KoikatuAPI.Logger.LogMessage((object)string.Format("AccessoriesCopied - ids: {0}, src:{1}, dst:{2}", string.Join(", ", args.CopiedSlotIndexes.Select((int x) => x.ToString()).ToArray()), args.CopySource, args.CopyDestination));
					ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
					eventLogger.Begin("OnAccessoryKindChanged", null);
					AccessoriesApi.AccessoriesCopied.SafeInvokeWithLogging(delegate(EventHandler<AccessoryCopyEventArgs> handler)
					{
						handler(instance, args);
					}, "AccessoriesCopied", eventLogger);
					eventLogger.End();
				}
				else
				{
					AccessoriesApi.AccessoriesCopied.SafeInvoke(delegate(EventHandler<AccessoryCopyEventArgs> handler)
					{
						handler(instance, args);
					});
				}
			}
			catch (Exception ex)
			{
				KoikatuAPI.Logger.LogError((object)("Crash in AccessoriesCopied event: " + ex));
			}
		}

		private static void OnChangeAcs(object instance, int selSrc, int selDst)
		{
			AccessoryTransferEventArgs args = new AccessoryTransferEventArgs(selSrc, selDst);
			if (KoikatuAPI.EnableDebugLogging)
			{
				KoikatuAPI.Logger.LogMessage((object)$"AccessoryTransferred - srcId:{selSrc}, dstId:{selDst}");
				ApiEventExecutionLogger eventLogger = ApiEventExecutionLogger.GetEventLogger();
				eventLogger.Begin("OnChangeAcs", selSrc + " -> " + selDst);
				AccessoriesApi.AccessoryTransferred.SafeInvokeWithLogging(delegate(EventHandler<AccessoryTransferEventArgs> handler)
				{
					handler(instance, args);
				}, "AccessoryTransferred", eventLogger);
				eventLogger.End();
			}
			else
			{
				AccessoriesApi.AccessoryTransferred.SafeInvoke(delegate(EventHandler<AccessoryTransferEventArgs> handler)
				{
					handler(instance, args);
				});
			}
		}

		/// <summary>
		/// Used to tell non-automated plugins that accessory kind has changed
		/// </summary>
		internal static void AutomaticControlVisibility()
		{
			int selectedMakerAccSlot = SelectedMakerAccSlot;
			if (selectedMakerAccSlot >= 0)
			{
				PartsInfo partsInfo = GetPartsInfo(selectedMakerAccSlot);
				bool showAccControls = partsInfo.type != 120;
				MakerInterfaceCreator.AutomaticAccessoryControlVisibility(showAccControls);
			}
		}
	}
	/// <summary>
	/// A wrapper for custom controls used in accessory window (added by using <see cref="M:KKAPI.Maker.MakerAPI.AddAccessoryWindowControl``1(``0)" />).
	/// It abstracts away switching between accessory slots and provides a simple list of values for each accessory.
	/// </summary>
	/// <typeparam name="T">Type of the control to be wrapped. The control has to be added by using <see cref="M:KKAPI.Maker.MakerAPI.AddAccessoryWindowControl``1(``0)" /> or results will be undefined.</typeparam>
	/// <typeparam name="TVal">Type of the control's value.</typeparam>
	public class AccessoryControlWrapper<T, TVal> where T : BaseEditableGuiEntry<TVal>
	{
		private readonly TVal _defaultValue;

		private readonly Dictionary<int, TVal> _values = new Dictionary<int, TVal>();

		private bool _isDisposed;

		/// <summary>
		/// The wrapped control.
		/// </summary>
		public T Control { get; }

		/// <summary>
		/// Index of the currently selected accessory.
		/// </summary>
		public int CurrentlySelectedIndex => AccessoriesApi.SelectedMakerAccSlot;

		/// <summary>
		/// If true, the control has been disposed and can no longer be used, likely because the character maker exited.
		/// A new control has to be created to be used again.
		/// </summary>
		public bool IsDisposed => CheckDisposed();

		/// <summary>
		/// Fired when the value of this control changes for any of the accessories.
		/// </summary>
		public event EventHandler<AccessoryWindowControlValueChangedEventArgs<TVal>> ValueChanged;

		/// <summary>
		/// Fired when the currently visible accessory was changed by the user clicking on one of the slots.
		/// </summary>
		public event EventHandler<AccessorySlotEventArgs> VisibleIndexChanged;

		/// <summary>
		/// Fires when user selects a different accessory in the accessory window.
		/// </summary>
		public event EventHandler<AccessorySlotEventArgs> AccessoryKindChanged;

		/// <summary>
		/// Fires after user copies accessories between coordinates by using the Copy window.
		/// </summary>
		public static event EventHandler<AccessoryCopyEventArgs> AccessoriesCopied;

		/// <summary>
		/// Fires after user copies an accessory within a single coordinate by using the Transfer window.
		/// </summary>
		public static event EventHandler<AccessoryTransferEventArgs> AccessoryTransferred;

		/// <summary>
		/// Create a new wrapper.
		/// </summary>
		/// <param name="control">Control to be wrapped. The control has to be added by using <see cref="M:KKAPI.Maker.MakerAPI.AddAccessoryWindowControl``1(``0)" /> or results will be undefined.</param>
		public AccessoryControlWrapper(T control)
		{
			if (control == null)
			{
				throw new ArgumentNullException("control");
			}
			Control = control;
			_defaultValue = control.Value;
			ObservableExtensions.Subscribe<TVal>(control.ValueChanged, (Action<TVal>)delegate(TVal val)
			{
				SetValue(AccessoriesApi.SelectedMakerAccSlot, val);
			});
			AccessoriesApi.SelectedMakerAccSlotChanged += OnSelectedMakerAccSlotChanged;
			AccessoriesApi.AccessoryKindChanged += OnAccessoryKindChanged;
			AccessoriesApi.AccessoriesCopied += OnAccessoriesCopied;
			AccessoriesApi.AccessoryTransferred += OnAccessoryTransferred;
		}

		private void OnAccessoryTransferred(object sender, AccessoryTransferEventArgs e)
		{
			if (!CheckDisposed())
			{
				AccessoryControlWrapper<T, TVal>.AccessoryTransferred?.Invoke(sender, e);
			}
		}

		private void OnAccessoriesCopied(object sender, AccessoryCopyEventArgs e)
		{
			if (!CheckDisposed())
			{
				AccessoryControlWrapper<T, TVal>.AccessoriesCopied?.Invoke(sender, e);
			}
		}

		private void OnAccessoryKindChanged(object sender, AccessorySlotEventArgs accessorySlotEventArgs)
		{
			if (!CheckDisposed())
			{
				this.AccessoryKindChanged?.Invoke(sender, accessorySlotEventArgs);
			}
		}

		private void OnSelectedMakerAccSlotChanged(object o, AccessorySlotEventArgs accessorySlotEventArgs)
		{
			if (!CheckDisposed())
			{
				Control.SetValue(GetValue(accessorySlotEventArgs.SlotIndex), fireEvents: false);
				this.VisibleIndexChanged?.Invoke(o, accessorySlotEventArgs);
			}
		}

		/// <summary>
		/// Get value of the control for the specified accessory.
		/// </summary>
		public TVal GetValue(int accessoryIndex)
		{
			CheckDisposedThrow();
			CheckIndexRangeThrow(accessoryIndex);
			if (_values.TryGetValue(accessoryIndex, out var value))
			{
				return value;
			}
			return _defaultValue;
		}

		/// <summary>
		/// Get value of the control for the currently selected accessory.
		/// </summary>
		public TVal GetSelectedValue()
		{
			return GetValue(CurrentlySelectedIndex);
		}

		/// <summary>
		/// Set value of the control for the specified accessory.
		/// </summary>
		/// <param name="accessoryIndex">Index of the accessory to set the value for</param>
		/// <param name="value">Value to set</param>
		public void SetValue(int accessoryIndex, TVal value)
		{
			SetValue(accessoryIndex, value, fireEvents: true);
		}

		/// <summary>
		/// Set value of the control for the specified accessory.
		/// </summary>
		/// <param name="accessoryIndex">Index of the accessory to set the value for</param>
		/// <param name="value">Value to set</param>
		/// <param name="fireEvents">Fire the <see cref="E:KKAPI.Maker.AccessoryControlWrapper`2.ValueChanged" /> event if the value actually changed.</param>
		public void SetValue(int accessoryIndex, TVal value, bool fireEvents)
		{
			CheckDisposedThrow();
			if (accessoryIndex >= 0)
			{
				CheckIndexRangeThrow(accessoryIndex);
				_values[accessoryIndex] = value;
				if (AccessoriesApi.SelectedMakerAccSlot == accessoryIndex)
				{
					Control.SetValue(value, fireEvents: false);
				}
				if (fireEvents)
				{
					this.ValueChanged?.Invoke(this, new AccessoryWindowControlValueChangedEventArgs<TVal>(value, CurrentlySelectedIndex));
				}
			}
		}

		/// <summary>
		/// Set value of the control for the currently selected accessory.
		/// </summary>
		/// <param name="value">Value to set</param>
		public void SetSelectedValue(TVal value)
		{
			SetSelectedValue(value, fireEvents: false);
		}

		/// <summary>
		/// Set value of the control for the currently selected accessory.
		/// </summary>
		/// <param name="value">Value to set</param>
		/// <param name="fireEvents">Fire the <see cref="E:KKAPI.Maker.AccessoryControlWrapper`2.ValueChanged" /> event if the value actually changed.</param>
		public void SetSelectedValue(TVal value, bool fireEvents)
		{
			SetValue(CurrentlySelectedIndex, value, fireEvents);
		}

		private static void CheckIndexRangeThrow(int accessoryIndex)
		{
			if (accessoryIndex < 0 || accessoryIndex >= AccessoriesApi.GetMakerAccessoryCount())
			{
				throw new IndexOutOfRangeException("accessoryIndex has to be between 0 and AccessoriesApi.GetCvsAccessoryCount() - 1");
			}
		}

		private void CheckDisposedThrow()
		{
			if (CheckDisposed())
			{
				throw new ObjectDisposedException("The control has been disposed. Controls only live in Maker, and you need to create a new one every time maker starts");
			}
		}

		private bool CheckDisposed()
		{
			if (_isDisposed)
			{
				return true;
			}
			if (Control.IsDisposed)
			{
				_isDisposed = true;
				_values.Clear();
				this.ValueChanged = null;
				this.VisibleIndexChanged = null;
				this.AccessoryKindChanged = null;
				AccessoryControlWrapper<T, TVal>.AccessoryTransferred = null;
				AccessoriesApi.SelectedMakerAccSlotChanged -= OnSelectedMakerAccSlotChanged;
				AccessoriesApi.AccessoryKindChanged -= OnAccessoryKindChanged;
				AccessoriesApi.AccessoryTransferred -= OnAccessoryTransferred;
				AccessoryControlWrapper<T, TVal>.AccessoriesCopied = null;
				AccessoriesApi.AccessoriesCopied -= OnAccessoriesCopied;
				return true;
			}
			return false;
		}
	}
	/// <summary>
	/// Event args for events that are related to accessory control visibility.
	/// </summary>
	public class AccessoryContolVisibilityArgs : EventArgs
	{
		/// <summary>
		/// Visibility state of accessory control
		/// </summary>
		public bool Show { get; }

		/// <inheritdoc />
		public AccessoryContolVisibilityArgs(bool _show)
		{
			Show = _show;
		}
	}
	/// <summary>
	/// Event args for events that are related to accessory slot indexes.
	/// </summary>
	public class AccessorySlotEventArgs : EventArgs
	{
		/// <summary>
		/// Currently opened accessory slot index. 0-indexed.
		/// </summary>
		public int SlotIndex { get; }

		/// <summary>
		/// Get accessory UI entry in maker.
		/// </summary>
		[Obsolete]
		public CvsAccessory CvsAccessory => AccessoriesApi.GetCvsAccessory(SlotIndex);

		/// <summary>
		/// Get accessory component.
		/// </summary>
		[Obsolete]
		public ChaAccessoryComponent AccessoryComponent => MakerAPI.GetCharacterControl().GetAccessory(SlotIndex);

		/// <inheritdoc />
		public AccessorySlotEventArgs(int slotIndex)
		{
			SlotIndex = slotIndex;
		}
	}
	/// <summary>
	/// Event args for accessory transfer events.
	/// </summary>
	public class AccessoryTransferEventArgs : EventArgs
	{
		/// <summary>
		/// Index of the source accessory.
		/// </summary>
		public int SourceSlotIndex { get; }

		/// <summary>
		/// Index the source accessory is copied to.
		/// </summary>
		public int DestinationSlotIndex { get; }

		/// <inheritdoc />
		public AccessoryTransferEventArgs(int sourceSlotIndex, int destinationSlotIndex)
		{
			SourceSlotIndex = sourceSlotIndex;
			DestinationSlotIndex = destinationSlotIndex;
		}
	}
	/// <summary>
	/// Event args used in <see cref="T:KKAPI.Maker.AccessoryControlWrapper`2" />.
	/// </summary>
	public sealed class AccessoryWindowControlValueChangedEventArgs<TVal> : EventArgs
	{
		/// <summary>
		/// Newly assigned value.
		/// </summary>
		public TVal NewValue { get; }

		/// <summary>
		/// Index of the accessory the value was assigned to.
		/// </summary>
		public int SlotIndex { get; }

		/// <inheritdoc />
		public AccessoryWindowControlValueChangedEventArgs(TVal newValue, int slotIndex)
		{
			NewValue = newValue;
			SlotIndex = slotIndex;
		}
	}
	/// <summary>
	/// API for modifying the process of saving cards in maker.
	/// </summary>
	public static class MakerCardSave
	{
		/// <summary>
		/// Used for modifying card save paths. Parameter is the original path, return the changed path.
		/// </summary>
		public delegate string DirectoryPathModifier(string currentDirectoryPath);

		/// <summary>
		/// Used for modifying card file names. Parameter is the original name, return the changed name.
		/// </summary>
		public delegate string CardNameModifier(string currentCardName);

		private static readonly List<KeyValuePair<DirectoryPathModifier, CardNameModifier>> _modifiers;

		static MakerCardSave()
		{
			//IL_0055: Unknown result type (might be due to invalid IL or missing references)
			//IL_005b: Expected O, but got Unknown
			//IL_005e: Unknown result type (might be due to invalid IL or missing references)
			//IL_006c: Expected O, but got Unknown
			_modifiers = new List<KeyValuePair<DirectoryPathModifier, CardNameModifier>>();
			try
			{
				MethodBase methodBase = FindSaveMethod();
				KoikatuAPI.Logger.LogDebug((object)("Save method found for patching MakerCardSave - " + methodBase.Name));
				MethodInfo methodInfo = AccessTools.Method(typeof(MakerCardSave), "CardSavePatch", (Type[])null, (Type[])null) ?? throw new MissingMethodException("could not find CardSavePatch");
				Harmony val = new Harmony("MakerCardSave");
				val.Patch(methodBase, new HarmonyMethod(methodInfo), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			}
			catch (Exception ex)
			{
				KoikatuAPI.Logger.LogError((object)("Patching MakerCardSave failed! " + ex));
			}
		}

		/// <summary>
		/// Add a function that can modify the path of the saved cards.
		/// Use sparingly and insert/replace parts of the path instead of overwriting the whole path to keep compatibility with other plugins.
		/// </summary>
		/// <param name="directoryPathModifier">Modifier for the directory the card is saved to. Set to null if no change is required.</param>
		/// <param name="filenameModifier">Modifier for the name the card file itself. Set to null if no change is required.</param>
		public static void RegisterNewCardSavePathModifier(DirectoryPathModifier directoryPathModifier, CardNameModifier filenameModifier)
		{
			_modifiers.Add(new KeyValuePair<DirectoryPathModifier, CardNameModifier>(directoryPathModifier, filenameModifier));
		}

		private static MethodBase FindSaveMethod()
		{
			//IL_0062: Unknown result type (might be due to invalid IL or missing references)
			//IL_006c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0072: Expected O, but got Unknown
			//IL_0073: Unknown result type (might be due to invalid IL or missing references)
			//IL_007a: Expected O, but got Unknown
			MethodInfo targetMethod = AccessTools.Method(typeof(CustomControl), "Start", (Type[])null, (Type[])null);
			FieldInfo btnSaveField = AccessTools.Field(typeof(CustomControl), "btnSave") ?? throw new MissingFieldException("could not find btnSave");
			MethodInfo moveNext = CoroutineUtils.GetMoveNext(targetMethod);
			if (moveNext == null)
			{
				throw new ArgumentNullException("movenext");
			}
			ILContext val = new ILContext(new DynamicMethodDefinition((MethodBase)moveNext).Definition);
			ILCursor val2 = new ILCursor(val);
			val2.GotoNext(new Func<Instruction, bool>[1]
			{
				(Instruction instruction) => ILPatternMatchingExt.MatchLdfld(instruction, btnSaveField)
			});
			MethodReference targetMethodReference = null;
			val2.GotoNext(new Func<Instruction, bool>[1]
			{
				(Instruction instruction) => ILPatternMatchingExt.MatchLdftn(instruction, ref targetMethodReference)
			});
			if (targetMethodReference == null)
			{
				throw new ArgumentNullException("targetMethodReference");
			}
			return ReflectionHelper.ResolveReflection(targetMethodReference);
		}

		private static bool CardSavePatch(CustomControl __instance)
		{
			if (!MakerAPI.InsideMaker || !_modifiers.Any((KeyValuePair<DirectoryPathModifier, CardNameModifier> x) => x.Key != null || x.Value != null))
			{
				return true;
			}
			try
			{
				Sound.Play((SystemSE)5);
				ChaControl chaCtrl = Singleton<CustomBase>.Instance.chaCtrl;
				bool flag = ((ChaInfo)chaCtrl).sex == 0;
				string text = UserData.Path + (flag ? "chara/male/" : "chara/female/");
				string text2 = (__instance.saveNew ? string.Format("KoikatsuSun_{0}_{1:yyyyMMddHHmmssfff}", flag ? "M" : "F", DateTime.Now) : __instance.saveFileName);
				foreach (KeyValuePair<DirectoryPathModifier, CardNameModifier> modifier in _modifiers)
				{
					if (modifier.Key != null)
					{
						text = modifier.Key(text);
					}
					if (modifier.Value != null && __instance.saveNew)
					{
						text2 = modifier.Value(text2);
					}
				}
				string text3 = Path.Combine(text, text2);
				((ChaInfo)chaCtrl).chaFile.SaveCharaFile(text3, byte.MaxValue, false);
				if ((Object)(object)__instance.saveFileListCtrl != (Object)null)
				{
					CustomCharaFile val = Object.FindObjectOfType<CustomCharaFile>();
					if ((Object)(object)val != (Object)null)
					{
						RefreshThumbs(val);
					}
				}
				__instance.saveMode = false;
				return false;
			}
			catch (Exception ex)
			{
				KoikatuAPI.Logger.LogError((object)ex);
				return true;
			}
		}

		private static void RefreshThumbs(CustomCharaFile listCtrl)
		{
			Traverse val = Traverse.Create((object)listCtrl);
			Traverse val2 = val.Method("Initialize", new object[2] { true, false });
			if (val2.MethodExists())
			{
				val2.GetValue();
			}
			else
			{
				val.Method("Initialize", Array.Empty<object>()).GetValue();
			}
		}
	}
	/// <summary>
	/// Useful values from the character maker. Mostly built-in categories for use with registering custom controls.
	/// </summary>
	public static class MakerConstants
	{
		public static class Face
		{
			public static MakerCategory All => GetBuiltInCategory("00_FaceTop", "tglAll");

			public static MakerCategory Ear => GetBuiltInCategory("00_FaceTop", "tglEar");

			public static MakerCategory Chin => GetBuiltInCategory("00_FaceTop", "tglChin");

			public static MakerCategory Cheek => GetBuiltInCategory("00_FaceTop", "tglCheek");

			public static MakerCategory Eyebrow => GetBuiltInCategory("00_FaceTop", "tglEyebrow");

			public static MakerCategory Eye => GetBuiltInCategory("00_FaceTop", "tglEye01");

			public static MakerCategory Iris => GetBuiltInCategory("00_FaceTop", "tglEye02");

			public static MakerCategory Nose => GetBuiltInCategory("00_FaceTop", "tglNose");

			public static MakerCategory Mouth => GetBuiltInCategory("00_FaceTop", "tglMouth");

			public static MakerCategory Mole => GetBuiltInCategory("00_FaceTop", "tglMole");

			public static MakerCategory Makeup => GetBuiltInCategory("00_FaceTop", "tglMakeup");

			public static MakerCategory Shape => GetBuiltInCategory("00_FaceTop", "tglShape");
		}

		public static class Body
		{
			public static MakerCategory All => GetBuiltInCategory("01_BodyTop", "tglAll");

			public static MakerCategory Breast => GetBuiltInCategory("01_BodyTop", "tglBreast");

			public static MakerCategory Upper => GetBuiltInCategory("01_BodyTop", "tglUpper");

			public static MakerCategory Lower => GetBuiltInCategory("01_BodyTop", "tglLower");

			public static MakerCategory Arm => GetBuiltInCategory("01_BodyTop", "tglArm");

			public static MakerCategory Leg => GetBuiltInCategory("01_BodyTop", "tglLeg");

			public static MakerCategory Nail => GetBuiltInCategory("01_BodyTop", "tglNail");

			public static MakerCategory Underhair => GetBuiltInCategory("01_BodyTop", "tglUnderhair");

			public static MakerCategory Sunburn => GetBuiltInCategory("01_BodyTop", "tglSunburn");

			public static MakerCategory Paint => GetBuiltInCategory("01_BodyTop", "tglPaint");

			public static MakerCategory Shape => GetBuiltInCategory("01_BodyTop", "tglShape");
		}

		public static class Hair
		{
			public static MakerCategory Common => GetBuiltInCategory("02_HairTop", "common");

			public static MakerCategory Back => GetBuiltInCategory("02_HairTop", "tglBack");

			public static MakerCategory Front => GetBuiltInCategory("02_HairTop", "tglFront");

			public static MakerCategory Side => GetBuiltInCategory("02_HairTop", "tglSide");

			public static MakerCategory Extension => GetBuiltInCategory("02_HairTop", "tglExtension");

			public static MakerCategory Etc => GetBuiltInCategory("02_HairTop", "tglEtc");
		}

		public static class Clothes
		{
			public static MakerCategory Top => GetBuiltInCategory("03_ClothesTop", "tglTop");

			public static MakerCategory Bottom => GetBuiltInCategory("03_ClothesTop", "tglBot");

			public static MakerCategory Bra => GetBuiltInCategory("03_ClothesTop", "tglBra");

			public static MakerCategory Shorts => GetBuiltInCategory("03_ClothesTop", "tglShorts");

			public static MakerCategory Gloves => GetBuiltInCategory("03_ClothesTop", "tglGloves");

			public static MakerCategory Panst => GetBuiltInCategory("03_ClothesTop", "tglPanst");

			public static MakerCategory Socks => GetBuiltInCategory("03_ClothesTop", "tglSocks");

			public static MakerCategory OuterShoes => GetBuiltInCategory("03_ClothesTop", "tglOuterShoes");

			public static MakerCategory Copy => GetBuiltInCategory("03_ClothesTop", "tglCopy");
		}

		public static class Parameter
		{
			public static MakerCategory Character => GetBuiltInCategory("05_ParameterTop", "tglCharactor");

			public static MakerCategory CharacterEx => GetBuiltInCategory("05_ParameterTop", "tglCharactorEx");

			public static MakerCategory H => GetBuiltInCategory("05_ParameterTop", "tglH");

			public static MakerCategory QA => GetBuiltInCategory("05_ParameterTop", "tglQA");

			public static MakerCategory Attribute => GetBuiltInCategory("05_ParameterTop", "tglAttribute");

			public static MakerCategory ADK => GetBuiltInCategory("05_ParameterTop", "tglADK");
		}

		/// <summary>
		/// Default text color for maker controls.
		/// </summary>
		public static readonly Color DefaultControlTextColor = Color.white;

		private static readonly List<MakerCategory> _builtInCategories = new List<MakerCategory>
		{
			new MakerCategory("00_FaceTop", "tglAll", 10),
			new MakerCategory("00_FaceTop", "tglEar", 20),
			new MakerCategory("00_FaceTop", "tglChin", 30),
			new MakerCategory("00_FaceTop", "tglCheek", 40),
			new MakerCategory("00_FaceTop", "tglEyebrow", 50),
			new MakerCategory("00_FaceTop", "tglEye01", 60),
			new MakerCategory("00_FaceTop", "tglEye02", 70),
			new MakerCategory("00_FaceTop", "tglNose", 80),
			new MakerCategory("00_FaceTop", "tglMouth", 90),
			new MakerCategory("00_FaceTop", "tglMole", 100),
			new MakerCategory("00_FaceTop", "tglMakeup", 110),
			new MakerCategory("00_FaceTop", "tglShape", 120),
			new MakerCategory("01_BodyTop", "tglAll", 10),
			new MakerCategory("01_BodyTop", "tglBreast", 20),
			new MakerCategory("01_BodyTop", "tglUpper", 30),
			new MakerCategory("01_BodyTop", "tglLower", 40),
			new MakerCategory("01_BodyTop", "tglArm", 50),
			new MakerCategory("01_BodyTop", "tglLeg", 60),
			new MakerCategory("01_BodyTop", "tglNail", 70),
			new MakerCategory("01_BodyTop", "tglUnderhair", 80),
			new MakerCategory("01_BodyTop", "tglSunburn", 90),
			new MakerCategory("01_BodyTop", "tglPaint", 100),
			new MakerCategory("01_BodyTop", "tglShape", 110),
			new MakerCategory("02_HairTop", "common", 10),
			new MakerCategory("02_HairTop", "tglBack", 20),
			new MakerCategory("02_HairTop", "tglFront", 30),
			new MakerCategory("02_HairTop", "tglSide", 40),
			new MakerCategory("02_HairTop", "tglExtension", 50),
			new MakerCategory("02_HairTop", "tglEtc", 60),
			new MakerCategory("03_ClothesTop", "tglTop", 10),
			new MakerCategory("03_ClothesTop", "tglBot", 20),
			new MakerCategory("03_ClothesTop", "tglBra", 30),
			new MakerCategory("03_ClothesTop", "tglShorts", 40),
			new MakerCategory("03_ClothesTop", "tglGloves", 50),
			new MakerCategory("03_ClothesTop", "tglPanst", 60),
			new MakerCategory("03_ClothesTop", "tglSocks", 70),
			new MakerCategory("03_ClothesTop", "tglOuterShoes", 90),
			new MakerCategory("03_ClothesTop", "tglCopy", 100),
			new MakerCategory("05_ParameterTop", "tglCharactor", 10),
			new MakerCategory("05_ParameterTop", "tglCharactorEx", 20),
			new MakerCategory("05_ParameterTop", "tglH", 30),
			new MakerCategory("05_ParameterTop", "tglAttribute", 50),
			new MakerCategory("05_ParameterTop", "tglADK", 60),
			new MakerCategory("05_ParameterTop", "tglInterest", 70)
		};

		private static Dictionary<string, MakerCategory> _categoryLookup;

		/// <summary>
		/// All ategories that are built-into the character maker by default.
		/// </summary>
		public static IEnumerable<MakerCategory> BuiltInCategories => _builtInCategories;

		/// <summary>
		/// Quick search for a built-in category. If you know what category you want to use at 
		/// compile time you can use the shortcuts instead, e.g. <see cref="P:KKAPI.Maker.MakerConstants.Face.Ear" /> 
		/// </summary>
		public static MakerCategory GetBuiltInCategory(string category, string subCategory)
		{
			if (category == null)
			{
				throw new ArgumentNullException("category");
			}
			if (subCategory == null)
			{
				throw new ArgumentNullException("subCategory");
			}
			if (_categoryLookup == null)
			{
				_categoryLookup = new Dictionary<string, MakerCategory>();
				foreach (MakerCategory builtInCategory in _builtInCategories)
				{
					_categoryLookup.Add(MakeKey(builtInCategory.CategoryName, builtInCategory.SubCategoryName), builtInCategory);
				}
			}
			if (!_categoryLookup.TryGetValue(MakeKey(category, subCategory), out var value))
			{
				return null;
			}
			return value;
			static string MakeKey(string catName, string subCatName)
			{
				return catName + "|||" + subCatName;
			}
		}
	}
	internal static class MakerInterfaceCreator
	{
		[Serializable]
		[CompilerGenerated]
		private sealed class <>c
		{
			public static readonly <>c <>9 = new <>c();

			public static Action<bool> <>9__12_0;

			public static UnityAction <>9__12_1;

			public static Action<Color> <>9__12_2;

			public static Action<int> <>9__12_3;

			public static Action<int> <>9__12_4;

			public static Action<int> <>9__12_5;

			public static Action<int> <>9__12_6;

			public static Action<float> <>9__12_7;

			public static Action<string> <>9__12_8;

			public static Action<bool> <>9__12_9;

			public static Action<bool> <>9__12_10;

			public static Action<bool> <>9__12_11;

			public static Action<bool> <>9__12_12;

			public static Action<bool> <>9__12_13;

			public static Action<bool> <>9__12_14;

			public static Action<bool> <>9__12_15;

			public static Action<Color> <>9__12_16;

			public static Func<BaseGuiEntry, string> <>9__15_1;

			public static Func<BaseGuiEntry, string> <>9__16_0;

			public static Func<IGrouping<string, BaseGuiEntry>, string> <>9__16_1;

			public static Func<BaseGuiEntry, bool> <>9__16_3;

			public static Func<Transform, bool> <>9__17_0;

			public static Func<Transform, string> <>9__17_1;

			public static Func<Transform, bool> <>9__19_0;

			public static Func<KeyValuePair<Transform, int>, int> <>9__21_1;

			public static Func<Transform, bool> <>9__22_0;

			public static Func<CustomFileWindow, bool> <>9__24_0;

			internal void <DebugControls>b__12_0(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			}

			internal void <DebugControls>b__12_1()
			{
				KoikatuAPI.Logger.LogMessage((object)"Clicked");
			}

			internal void <DebugControls>b__12_2(Color color)
			{
				//IL_0005: Unknown result type (might be due to invalid IL or missing references)
				KoikatuAPI.Logger.LogMessage((object)color);
			}

			internal void <DebugControls>b__12_3(int b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			}

			internal void <DebugControls>b__12_4(int b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			}

			internal void <DebugControls>b__12_5(int b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			}

			internal void <DebugControls>b__12_6(int b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			}

			internal void <DebugControls>b__12_7(float b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			}

			internal void <DebugControls>b__12_8(string b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			}

			internal void <DebugControls>b__12_9(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			}

			internal void <DebugControls>b__12_10(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			}

			internal void <DebugControls>b__12_11(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			}

			internal void <DebugControls>b__12_12(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			}

			internal void <DebugControls>b__12_13(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			}

			internal void <DebugControls>b__12_14(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			}

			internal void <DebugControls>b__12_15(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)$"Toggled to {b} in accessory slot index {AccessoriesApi.SelectedMakerAccSlot}");
			}

			internal void <DebugControls>b__12_16(Color b)
			{
				//IL_000a: Unknown result type (might be due to invalid IL or missing references)
				KoikatuAPI.Logger.LogMessage((object)$"Color to {b} in accessory slot index {AccessoriesApi.SelectedMakerAccSlot}");
			}

			internal string <CreateCustomControlsInCategory>b__15_1(BaseGuiEntry x)
			{
				return x.Category.SubCategoryName;
			}

			internal string <CreateCustomControlsInSubCategory>b__16_0(BaseGuiEntry x)
			{
				return x.GroupingID;
			}

			internal string <CreateCustomControlsInSubCategory>b__16_1(IGrouping<string, BaseGuiEntry> x)
			{
				return x.Key;
			}

			internal bool <CreateCustomControlsInSubCategory>b__16_3(BaseGuiEntry c)
			{
				return c.Visible.Value;
			}

			internal bool <CreateCustomAccessoryWindowControls>b__17_0(Transform x)
			{
				return ((Object)x).name.StartsWith("tglSlot");
			}

			internal string <CreateCustomAccessoryWindowControls>b__17_1(Transform x)
			{
				return ((Object)x).name;
			}

			internal bool <RemoveCustomControlsInSubCategory>b__19_0(Transform x)
			{
				return ((Object)x).name.EndsWith(BaseGuiEntry.GuiApiNameAppendix);
			}

			internal int <AddMissingSubCategories>b__21_1(KeyValuePair<Transform, int> x)
			{
				return x.Value;
			}

			internal bool <FixCategoryContentOffsets>b__22_0(Transform x)
			{
				return !((Object)x).name.Equals("imgOff");
			}

			internal bool <GetCharacterLoadFlags>b__24_0(CustomFileWindow i)
			{
				//IL_0001: Unknown result type (might be due to invalid IL or missing references)
				//IL_0007: Invalid comparison between Unknown and I4
				return (int)i.fwType == 1;
			}
		}

		private static readonly List<MakerCategory> _categories = new List<MakerCategory>();

		private static readonly List<BaseGuiEntry> _guiEntries = new List<BaseGuiEntry>();

		private static readonly List<BaseGuiEntry> _sidebarEntries = new List<BaseGuiEntry>();

		private static readonly List<BaseGuiEntry> _accessoryWindowEntries = new List<BaseGuiEntry>();

		private static readonly MakerCategory _accessorySlotWindowCategory = new MakerCategory("04_AccessoryTop", "Slots");

		private static bool _accessoryControlShowState = true;

		public static void RemoveCustomControls()
		{
			foreach (BaseGuiEntry item in _guiEntries.Concat(_sidebarEntries).Concat(_accessoryWindowEntries))
			{
				item.Dispose();
			}
			_guiEntries.Clear();
			_categories.Clear();
			_sidebarEntries.Clear();
			_accessoryWindowEntries.Clear();
			MakerLoadToggle.Reset();
			MakerCoordinateLoadToggle.Reset();
		}

		public static T AddControl<T>(T control) where T : BaseGuiEntry
		{
			if (control is MakerLoadToggle || control is MakerCoordinateLoadToggle || control is ISidebarControl)
			{
				throw new ArgumentException("Can't add " + control.GetType().FullName + " as a normal control", "control");
			}
			_guiEntries.Add(control);
			return control;
		}

		public static void AddSubCategory(MakerCategory category)
		{
			if (!_categories.Contains(category))
			{
				_categories.Add(category);
			}
			else
			{
				KoikatuAPI.Logger.LogInfo((object)$"Duplicate custom subcategory was added: {category} The duplicate will be ignored.");
			}
		}

		internal static void InitializeMaker()
		{
			MakerLoadToggle.Setup();
			MakerCoordinateLoadToggle.Setup();
			_accessoryControlShowState = true;
		}

		public static T AddAccessoryWindowControl<T>(T control) where T : BaseGuiEntry
		{
			return AddAccessoryWindowControl(control, automate_visible: false);
		}

		public static T AddAccessoryWindowControl<T>(T control, bool automate_visible) where T : BaseGuiEntry
		{
			control.Category = _accessorySlotWindowCategory;
			control.AutomateVisible = automate_visible;
			_accessoryWindowEntries.Add(control);
			return control;
		}

		public static void InitializeGuiEntries()
		{
			foreach (BaseGuiEntry guiEntry in _guiEntries)
			{
				guiEntry.Initialize();
			}
		}

		[Conditional("DEBUG")]
		private static void DebugControls()
		{
			//IL_00af: Unknown result type (might be due to invalid IL or missing references)
			//IL_0098: Unknown result type (might be due to invalid IL or missing references)
			//IL_009d: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a3: Expected O, but got Unknown
			//IL_04e1: Unknown result type (might be due to invalid IL or missing references)
			KoikatuAPI instance = KoikatuAPI.Instance;
			MakerCategory all = MakerConstants.Face.All;
			AddControl(new MakerSeparator(all, (BaseUnityPlugin)(object)instance));
			AddControl(new MakerSeparator(all, (BaseUnityPlugin)(object)instance));
			AddControl(new MakerSeparator(all, (BaseUnityPlugin)(object)instance));
			ObservableExtensions.Subscribe<bool>(AddControl(new MakerToggle(all, "test toggle", (BaseUnityPlugin)(object)instance)).ValueChanged, (Action<bool>)delegate(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			});
			ButtonClickedEvent onClick = AddControl(new MakerButton("test btn", all, (BaseUnityPlugin)(object)instance)).OnClick;
			object obj = <>c.<>9__12_1;
			if (obj == null)
			{
				UnityAction val = delegate
				{
					KoikatuAPI.Logger.LogMessage((object)"Clicked");
				};
				<>c.<>9__12_1 = val;
				obj = (object)val;
			}
			((UnityEvent)onClick).AddListener((UnityAction)obj);
			ObservableExtensions.Subscribe<Color>(AddControl(new MakerColor("test color", useAlpha: true, all, Color.magenta, (BaseUnityPlugin)(object)instance)).ValueChanged, (Action<Color>)delegate(Color color)
			{
				//IL_0005: Unknown result type (might be due to invalid IL or missing references)
				KoikatuAPI.Logger.LogMessage((object)color);
			});
			ObservableExtensions.Subscribe<int>(AddControl(new MakerDropdown("test toggle", new string[4] { "t0", "t1", "t2", "t3" }, all, 1, (BaseUnityPlugin)(object)instance)).ValueChanged, (Action<int>)delegate(int b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			});
			ObservableExtensions.Subscribe<int>(AddControl(new MakerRadioButtons(all, (BaseUnityPlugin)(object)instance, "radio btns", "b1", "b2")).ValueChanged, (Action<int>)delegate(int b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			});
			ObservableExtensions.Subscribe<int>(AddControl(new MakerRadioButtons(all, (BaseUnityPlugin)(object)instance, "radio btns 1 row", "b1", "b2", "b3", "b4", "b5", "b6", "b7", "b8")).ValueChanged, (Action<int>)delegate(int b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			});
			ObservableExtensions.Subscribe<int>(AddControl(new MakerRadioButtons(all, (BaseUnityPlugin)(object)instance, "radio btns 5 per row", "b1", "b2", "b3", "b4", "b5", "b6", "b7", "b8")
			{
				ColumnCount = 5
			}).ValueChanged, (Action<int>)delegate(int b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			});
			ObservableExtensions.Subscribe<float>(AddControl(new MakerSlider(all, "test slider", 0f, 1f, 1f, (BaseUnityPlugin)(object)instance)).ValueChanged, (Action<float>)delegate(float b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			});
			AddControl(new MakerText("test text test text test text test text test text test text test text test text test text test text", all, (BaseUnityPlugin)(object)instance));
			ObservableExtensions.Subscribe<string>(AddControl(new MakerTextbox(all, "test textbox", "String test", (BaseUnityPlugin)(object)instance)).ValueChanged, (Action<string>)delegate(string b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			});
			ObservableExtensions.Subscribe<bool>(MakerLoadToggle.AddLoadToggle(new MakerLoadToggle("Test toggle")).ValueChanged, (Action<bool>)delegate(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			});
			ObservableExtensions.Subscribe<bool>(MakerLoadToggle.AddLoadToggle(new MakerLoadToggle("Test toggle 2")).ValueChanged, (Action<bool>)delegate(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			});
			ObservableExtensions.Subscribe<bool>(MakerCoordinateLoadToggle.AddLoadToggle(new MakerCoordinateLoadToggle("Test toggle")).ValueChanged, (Action<bool>)delegate(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			});
			ObservableExtensions.Subscribe<bool>(MakerCoordinateLoadToggle.AddLoadToggle(new MakerCoordinateLoadToggle("Test toggle 2")).ValueChanged, (Action<bool>)delegate(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			});
			ObservableExtensions.Subscribe<bool>(AddSidebarControl(new SidebarToggle("Test toggle", initialValue: false, (BaseUnityPlugin)(object)instance)).ValueChanged, (Action<bool>)delegate(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			});
			ObservableExtensions.Subscribe<bool>(AddSidebarControl(new SidebarToggle("Test toggle2", initialValue: true, (BaseUnityPlugin)(object)instance)).ValueChanged, (Action<bool>)delegate(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)b);
			});
			ObservableExtensions.Subscribe<bool>(AddAccessoryWindowControl(new MakerToggle(all, "test toggle", null)).ValueChanged, (Action<bool>)delegate(bool b)
			{
				KoikatuAPI.Logger.LogMessage((object)$"Toggled to {b} in accessory slot index {AccessoriesApi.SelectedMakerAccSlot}");
			});
			ObservableExtensions.Subscribe<Color>(AddAccessoryWindowControl(new MakerColor("test accessory color", useAlpha: false, all, Color.cyan, (BaseUnityPlugin)(object)instance)
			{
				ColorBoxWidth = 230
			}).ValueChanged, (Action<Color>)delegate(Color b)
			{
				//IL_000a: Unknown result type (might be due to invalid IL or missing references)
				KoikatuAPI.Logger.LogMessage((object)$"Color to {b} in accessory slot index {AccessoriesApi.SelectedMakerAccSlot}");
			});
		}

		public static void CreateCustomControls()
		{
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0023: Expected O, but got Unknown
			foreach (Transform item in GameObject.Find("CvsMenuTree").transform)
			{
				Transform categoryTransfrom = item;
				CreateCustomControlsInCategory(categoryTransfrom);
			}
			Transform transform = GameObject.Find("CustomScene/CustomRoot/FrontUIGroup/CvsDraw/Top").transform;
			if (_sidebarEntries.Any())
			{
				SidebarSeparator sidebarSeparator = new SidebarSeparator((BaseUnityPlugin)(object)KoikatuAPI.Instance);
				sidebarSeparator.CreateControl(transform);
				foreach (BaseGuiEntry sidebarEntry in _sidebarEntries)
				{
					sidebarEntry.CreateControl(transform);
				}
				KoikatuAPI.Logger.LogDebug((object)($"Added {_sidebarEntries.Count} custom controls " + "to Control Panel sidebar"));
			}
			if (_accessoryWindowEntries.Any())
			{
				CreateCustomAccessoryWindowControls();
			}
			MakerLoadToggle.CreateCustomToggles();
			MakerCoordinateLoadToggle.CreateCustomToggles();
		}

		private static void MakeSidebarScrollable(Transform sidebarTop)
		{
			//IL_006f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0076: Expected O, but got Unknown
			//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
			((Behaviour)((Component)sidebarTop.Find("sldEyeOpen/Slider")).GetComponent<ObservableScrollTrigger>()).enabled = false;
			((Behaviour)((Component)sidebarTop.Find("sldMouthOpen/Slider")).GetComponent<ObservableScrollTrigger>()).enabled = false;
			((Behaviour)((Component)sidebarTop.Find("sldLightingX/Slider")).GetComponent<ObservableScrollTrigger>()).enabled = false;
			((Behaviour)((Component)sidebarTop.Find("sldLightingY/Slider")).GetComponent<ObservableScrollTrigger>()).enabled = false;
			List<Transform> list = new List<Transform>();
			foreach (Transform item2 in sidebarTop)
			{
				Transform item = item2;
				list.Add(item);
			}
			GameObject val = DefaultControls.CreateScrollView(default(Resources));
			((Object)val).name = "SidebarScrollView";
			val.transform.SetParent(((Component)sidebarTop).transform, false);
			ScrollRect component = val.GetComponent<ScrollRect>();
			component.horizontal = false;
			component.scrollSensitivity = 40f;
			component.movementType = (MovementType)2;
			component.horizontalScrollbarVisibility = (ScrollbarVisibility)1;
			component.verticalScrollbarVisibility = (ScrollbarVisibility)1;
			Object.DestroyImmediate((Object)(object)((Component)component).GetComponent<Image>());
			Object.DestroyImmediate((Object)(object)((Component)component.horizontalScrollbar).gameObject);
			Object.DestroyImmediate((Object)(object)((Component)component.verticalScrollbar).gameObject);
			((Component)component).gameObject.AddComponent<LayoutElement>();
			((HorizontalOrVerticalLayoutGroup)((Component)sidebarTop).GetComponent<VerticalLayoutGroup>()).childForceExpandHeight = true;
			VerticalLayoutGroup val2 = ((Component)component.content).gameObject.AddComponent<VerticalLayoutGroup>();
			((HorizontalOrVerticalLayoutGroup)val2).childControlWidth = true;
			((HorizontalOrVerticalLayoutGroup)val2).childControlHeight = true;
			((HorizontalOrVerticalLayoutGroup)val2).childForceExpandWidth = true;
			((HorizontalOrVerticalLayoutGroup)val2).childForceExpandHeight = false;
			((Component)component.content).gameObject.AddComponent<ContentSizeFitter>().verticalFit = (FitMode)2;
			foreach (Transform item3 in list)
			{
				item3.SetParent((Transform)(object)component.content);
			}
		}

		private static void CreateCustomControlsInCategory(Transform categoryTransfrom)
		{
			foreach (IGrouping<string, BaseGuiEntry> item in from x in _guiEntries
				where x.Category.CategoryName == ((Object)categoryTransfrom).name
				group x by x.Category.SubCategoryName)
			{
				Transform val = categoryTransfrom.Find(item.Key);
				if ((Object)(object)val != (Object)null)
				{
					CreateCustomControlsInSubCategory(val, item.ToList());
					continue;
				}
				KoikatuAPI.Logger.LogError((object)($"Failed to add {item.Count()} custom controls " + "to " + ((Object)categoryTransfrom).name + "/" + item.Key + " - The category was not registered with AddSubCategory."));
			}
		}

		private static void CreateCustomControlsInSubCategory(Transform subCategoryTransform, ICollection<BaseGuiEntry> entriesToAdd, bool accessorieswindow = false)
		{
			if (entriesToAdd.Count == 0)
			{
				return;
			}
			Transform val = FindSubcategoryContentParent(subCategoryTransform);
			bool flag = val.childCount > 1;
			foreach (IGrouping<string, BaseGuiEntry> item in from x in entriesToAdd
				group x by x.GroupingID into x
				orderby x.Key
				select x)
			{
				List<BaseGuiEntry> controlList = item.ToList();
				MakerSeparator seperator;
				bool inited;
				if (flag)
				{
					seperator = new MakerSeparator(new MakerCategory(null, null), (BaseUnityPlugin)(object)KoikatuAPI.Instance);
					inited = false;
					foreach (BaseGuiEntry item2 in controlList)
					{
						ObservableExtensions.Subscribe<bool>((IObservable<bool>)item2.Visible, (Action<bool>)delegate
						{
							UpdateSidebarVisibility();
						});
					}
					inited = true;
					UpdateSidebarVisibility();
					seperator.CreateControl(val);
				}
				foreach (BaseGuiEntry item3 in controlList)
				{
					item3.CreateControl(val);
				}
				flag = true;
				void UpdateSidebarVisibility()
				{
					if (inited)
					{
						bool flag2 = controlList.Any((BaseGuiEntry c) => c.Visible.Value);
						if (flag2 != seperator.Visible.Value)
						{
							seperator.Visible.OnNext(flag2);
						}
					}
				}
			}
			MakerCategory category = entriesToAdd.First().Category;
			KoikatuAPI.Logger.LogDebug((object)($"Added {entriesToAdd.Count} custom controls " + "to " + category.CategoryName + "/" + category.SubCategoryName));
		}

		private static void CreateCustomAccessoryWindowControls()
		{
			CustomAcsChangeSlot val = Object.FindObjectOfType<CustomAcsChangeSlot>();
			if ((Object)(object)val == (Object)null)
			{
				throw new ArgumentNullException("customAcsChangeSlot");
			}
			GameObject val2 = TransformFindEx.FindLoop(((Component)val).transform, "tglSlot01");
			if ((Object)(object)val2 == (Object)null)
			{
				throw new ArgumentNullException("tglSlot01GameObject");
			}
			Transform parent = val2.transform.parent;
			foreach (Transform item in from Transform x in (IEnumerable)parent
				where ((Object)x).name.StartsWith("tglSlot")
				orderby ((Object)x).name
				select x)
			{
				Transform val3 = FindSubcategoryContentParent(item);
				string[] array = new string[2] { "txtExplanation", "txtAcsExplanation" };
				foreach (string text in array)
				{
					Transform val4 = val3.Find(text);
					if ((Object)(object)val4 != (Object)null)
					{
						((Behaviour)((Component)val4).GetComponent<LayoutElement>()).enabled = false;
						((Component)((IEnumerable)val4).Cast<Transform>().First()).gameObject.SetActive(false);
					}
				}
				CreateCustomControlsInSubCategory(item, _accessoryWindowEntries, accessorieswindow: true);
			}
			AccessoriesApi.AutomaticControlVisibility();
		}

		internal static void OnMakerAccSlotAdded(Transform newSlotTransform)
		{
			if (MakerAPI.InsideAndLoaded)
			{
				RemoveCustomControlsInSubCategory(newSlotTransform);
				CreateCustomControlsInSubCategory(newSlotTransform, _accessoryWindowEntries);
			}
		}

		private static void RemoveCustomControlsInSubCategory(Transform newSlotTransform)
		{
			Transform source = FindSubcategoryContentParent(newSlotTransform);
			foreach (Transform item in from Transform x in (IEnumerable)source
				where ((Object)x).name.EndsWith(BaseGuiEntry.GuiApiNameAppendix)
				select x)
			{
				Object.Destroy((Object)(object)((Component)item).gameObject);
			}
		}

		internal static Transform FindSubcategoryContentParent(Transform categorySubTransform)
		{
			Transform val = categorySubTransform.Find("Scroll View/Viewport/Content");
			if ((Object)(object)val != (Object)null)
			{
				return val;
			}
			Transform imgoff = categorySubTransform.Find("imgOff");
			if ((Object)(object)imgoff == (Object)null)
			{
				return categorySubTransform;
			}
			Transform val2 = ((IEnumerable)categorySubTransform).Cast<Transform>().First((Transform x) => (Object)(object)x != (Object)(object)imgoff);
			return val2.Find("Scroll View/Viewport/Content") ?? val2;
		}

		internal static void AddMissingSubCategories(UI_ToggleGroupCtrl mainCategory)
		{
			//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
			//IL_00e1: Expected O, but got Unknown
			Transform transform = ((Component)mainCategory).transform;
			if (((Object)transform).name == "04_AccessoryTop" || ((Object)transform).name == "06_SystemTop")
			{
				return;
			}
			bool flag = ((Object)transform).name == "02_HairTop";
			List<KeyValuePair<Transform, int>> list = new List<KeyValuePair<Transform, int>>();
			foreach (MakerCategory category in _categories)
			{
				if (!(((Object)transform).name != category.CategoryName))
				{
					Transform key = transform.Find(category.SubCategoryName) ?? SubCategoryCreator.AddNewSubCategory(mainCategory, category);
					list.Add(new KeyValuePair<Transform, int>(key, category.Position));
				}
			}
			if (flag)
			{
				return;
			}
			foreach (Transform item in transform)
			{
				Transform subTransform = item;
				if (!list.Any((KeyValuePair<Transform, int> x) => (Object)(object)x.Key == (Object)(object)subTransform))
				{
					MakerCategory builtInCategory = MakerConstants.GetBuiltInCategory(((Object)transform).name, ((Object)subTransform).name);
					if (builtInCategory != null)
					{
						list.Add(new KeyValuePair<Transform, int>(subTransform, builtInCategory.Position));
					}
					else
					{
						KoikatuAPI.Logger.LogWarning((object)("Missing MakerCategory for existing transfrom " + ((Object)transform).name + " / " + ((Object)subTransform).name));
					}
				}
			}
			int num = 0;
			foreach (KeyValuePair<Transform, int> item2 in list.OrderBy((KeyValuePair<Transform, int> x) => x.Value))
			{
				item2.Key.SetSiblingIndex(num++);
			}
			((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(FixCategoryContentOffsets(mainCategory));
		}

		private static IEnumerator FixCategoryContentOffsets(UI_ToggleGroupCtrl mainCategory)
		{
			yield return null;
			int num = 0;
			foreach (Transform item in ((Component)mainCategory).transform)
			{
				Transform val = item;
				if (((Component)val).gameObject.activeSelf)
				{
					Transform val2 = ((IEnumerable)val).Cast<Transform>().First((Transform x) => !((Object)x).name.Equals("imgOff"));
					Vector3 localPosition = val2.localPosition;
					localPosition.y = 40 * num;
					val2.localPosition = localPosition;
					num++;
				}
			}
		}

		public static T AddSidebarControl<T>(T control) where T : BaseGuiEntry
		{
			_sidebarEntries.Add(control);
			return control;
		}

		public static CharacterLoadFlags GetCharacterLoadFlags()
		{
			CustomFileWindow val = Object.FindObjectsOfType<CustomFileWindow>().FirstOrDefault((CustomFileWindow i) => (int)i.fwType == 1);
			if ((Object)(object)val == (Object)null)
			{
				return null;
			}
			return new CharacterLoadFlags
			{
				Body = val.tglChaLoadBody.isOn,
				Clothes = val.tglChaLoadCoorde.isOn,
				Hair = val.tglChaLoadHair.isOn,
				Face = val.tglChaLoadFace.isOn,
				Parameters = val.tglChaLoadParam.isOn
			};
		}

		public static CoordinateLoadFlags GetCoordinateLoadFlags()
		{
			GameObject obj = GameObject.Find("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsMenuTree/06_SystemTop/cosFileControl/charaFileWindow/WinRect/CoordinateLoad/Select/tglItem01");
			Toggle val = ((obj != null) ? obj.GetComponentInChildren<Toggle>(true) : null);
			if ((Object)(object)val == (Object)null)
			{
				return null;
			}
			GameObject obj2 = GameObject.Find("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsMenuTree/06_SystemTop/cosFileControl/charaFileWindow/WinRect/CoordinateLoad/Select/tglItem02");
			Toggle val2 = ((obj2 != null) ? obj2.GetComponentInChildren<Toggle>(true) : null);
			if ((Object)(object)val2 == (Object)null)
			{
				return null;
			}
			return new CoordinateLoadFlags
			{
				Clothes = val.isOn,
				Accessories = val2.isOn
			};
		}

		internal static void AutomaticAccessoryControlVisibility(bool showAccControls)
		{
			MakerAPI.OnVisibilityTrigger(new AccessoryContolVisibilityArgs(showAccControls));
			if (_accessoryControlShowState == showAccControls)
			{
				return;
			}
			foreach (BaseGuiEntry accessoryWindowEntry in _accessoryWindowEntries)
			{
				if (accessoryWindowEntry.AutomateVisible)
				{
					accessoryWindowEntry.Visible.OnNext(showAccControls);
				}
			}
			_accessoryControlShowState = showAccControls;
		}
	}
}
namespace KKAPI.Maker.UI
{
	/// <summary>
	/// Base of custom controls that have a value that can be changed and watched for changes.
	/// </summary>
	public abstract class BaseEditableGuiEntry<TValue> : BaseGuiEntry
	{
		private readonly BehaviorSubject<TValue> _incomingValue;

		private readonly Subject<TValue> _outgoingValue;

		internal bool _firingEnabled;

		/// <summary>
		/// Buttons 1, 2, 3 are values 0, 1, 2
		/// </summary>
		public TValue Value
		{
			get
			{
				return _incomingValue.Value;
			}
			set
			{
				SetValue(value);
			}
		}

		/// <summary>
		/// Fired every time the value is changed, and once when the control is created.
		/// Buttons 1, 2, 3 are values 0, 1, 2
		/// </summary>
		public IObservable<TValue> ValueChanged => (IObservable<TValue>)_outgoingValue;

		/// <summary>
		/// Use to get value changes for controls. Fired by external value set and by SetNewValue.
		/// </summary>
		protected IObservable<TValue> BufferedValueChanged => (IObservable<TValue>)_incomingValue;

		/// <inheritdoc />
		protected BaseEditableGuiEntry(MakerCategory category, TValue initialValue, BaseUnityPlugin owner)
			: base(category, owner)
		{
			_incomingValue = new BehaviorSubject<TValue>(initialValue);
			_outgoingValue = new Subject<TValue>();
		}

		/// <summary>
		/// Set the new value and trigger the <see cref="P:KKAPI.Maker.UI.BaseEditableGuiEntry`1.ValueChanged" /> event if the control has been created and the value actually changed.
		/// </summary>
		/// <param name="newValue">Value to set</param>
		public void SetValue(TValue newValue)
		{
			SetValue(newValue, fireEvents: true);
		}

		/// <summary>
		/// Set the new value and optionally trigger the <see cref="P:KKAPI.Maker.UI.BaseEditableGuiEntry`1.ValueChanged" /> event if the control has been created.
		/// </summary>
		/// <param name="newValue">Value to set</param>
		/// <param name="fireEvents">Fire the <see cref="P:KKAPI.Maker.UI.BaseEditableGuiEntry`1.ValueChanged" /> event if the value actually changed.</param>
		public void SetValue(TValue newValue, bool fireEvents)
		{
			if (!object.Equals(newValue, _incomingValue.Value))
			{
				_incomingValue.OnNext(newValue);
				if (_firingEnabled && fireEvents)
				{
					_outgoingValue.OnNext(newValue);
				}
			}
		}

		internal override void CreateControl(Transform subCategoryList)
		{
			bool exists = base.Exists;
			_firingEnabled = false;
			base.CreateControl(subCategoryList);
			_firingEnabled = true;
			if (!exists)
			{
				_incomingValue.OnNext(_incomingValue.Value);
				if (!MakerAPI.InsideAndLoaded)
				{
					_outgoingValue.OnNext(_incomingValue.Value);
				}
			}
		}

		/// <inheritdoc />
		public override void Dispose()
		{
			_incomingValue.Dispose();
			_outgoingValue.Dispose();
			base.Dispose();
		}
	}
	/// <summary>
	/// Base of all custom character maker controls.
	/// </summary>
	public abstract class BaseGuiEntry : IDisposable
	{
		/// <summary>
		/// Added to the end of most custom controls to mark them as being created by this API.
		/// </summary>
		public static readonly string GuiApiNameAppendix = "(MakerAPI)";

		private static Transform _guiCacheTransfrom;

		internal readonly List<GameObject> _controlObjects = new List<GameObject>(1);

		private static readonly Type[] _localisationComponentTypes = (from t in typeof(Scene).Assembly.GetTypes()
			where string.Equals(t.Namespace, "Localize.Translate", StringComparison.Ordinal)
			where typeof(Component).IsAssignableFrom(t)
			select t).ToArray();

		/// <summary>
		/// Category and subcategory that this control is inside of.
		/// </summary>
		public MakerCategory Category { get; internal set; }

		/// <summary>
		/// Parent transform that holds temporary gui entries used to instantiate custom controls.
		/// </summary>
		protected internal static Transform GuiCacheTransfrom
		{
			get
			{
				//IL_0012: Unknown result type (might be due to invalid IL or missing references)
				//IL_0018: Expected O, but got Unknown
				if ((Object)(object)_guiCacheTransfrom == (Object)null)
				{
					GameObject val = new GameObject("MakerAPI Cache");
					val.transform.SetParent(((Component)KoikatuAPI.Instance).transform);
					_guiCacheTransfrom = val.transform;
				}
				return _guiCacheTransfrom;
			}
		}

		/// <summary>
		/// If true, the control has been disposed and can no longer be used, likely because the character maker exited.
		/// A new control has to be created to be used again.
		/// </summary>
		public bool IsDisposed { get; private set; }

		/// <summary>
		/// Text color of the control's description text (usually on the left).
		/// Can only set this before the control is created.
		/// </summary>
		public Color TextColor { get; set; } = MakerConstants.DefaultControlTextColor;

		/// <summary>
		/// The plugin that owns this custom control.
		/// </summary>
		public BaseUnityPlugin Owner { get; }

		/// <summary>
		/// ID used when grouping controls into groups separated by separators. Groups are sorted alphabetically.
		/// If multiple plugins use the same group, the controls are placed together.
		/// By default each plugin has its own group. Set to null to use the "misc" group.
		/// </summary>
		public string GroupingID { get; set; }

		/// <summary>
		/// If true, Api automates showing and hiding of accessory controls (hide if no accessory is selected)
		/// </summary>
		internal bool AutomateVisible { get; set; }

		/// <summary>
		/// The control is visible to the user (usually the same as it's GameObject being active).
		/// </summary>
		public BehaviorSubject<bool> Visible { get; }

		/// <summary>
		/// GameObject(s) of the control. Populated once instantiated.
		/// Contains 1 item in most cases, can contain multiple in case of accessory window controls.
		/// </summary>
		public IEnumerable<GameObject> ControlObjects => _controlObjects.Where((GameObject x) => (Object)(object)x != (Object)null);

		/// <summary>
		/// GameObject of the control. Populated once instantiated.
		/// If there are multiple objects, returns one of them. Use <see cref="P:KKAPI.Maker.UI.BaseGuiEntry.ControlObjects" /> in that case.
		/// </summary>
		public GameObject ControlObject => _controlObjects.FirstOrDefault((GameObject x) => (Object)(object)x != (Object)null);

		/// <summary>
		/// True if the control is currently instantiated in the scene
		/// </summary>
		public bool Exists => _controlObjects.Any((GameObject x) => (Object)(object)x != (Object)null);

		/// <summary>
		/// Create a new custom control
		/// </summary>
		/// <param name="category">Category the control will be created under</param>
		/// <param name="owner">Plugin that owns the control</param>
		protected BaseGuiEntry(MakerCategory category, BaseUnityPlugin owner)
		{
			//IL_000d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			Category = category;
			Owner = owner;
			BaseUnityPlugin owner2 = Owner;
			object obj;
			if (owner2 == null)
			{
				obj = null;
			}
			else
			{
				PluginInfo info = owner2.Info;
				obj = ((info != null) ? info.Metadata : null);
			}
			BepInPlugin val = (BepInPlugin)obj;
			if (val != null)
			{
				GroupingID = val.GUID;
			}
			Visible = new BehaviorSubject<bool>(true);
			ObservableExtensions.Subscribe<bool>((IObservable<bool>)Visible, (Action<bool>)delegate(bool b)
			{
				foreach (GameObject controlObject in ControlObjects)
				{
					controlObject.SetActive(b);
				}
			});
		}

		internal static void RemoveLocalisation(GameObject control)
		{
			Type[] localisationComponentTypes = _localisationComponentTypes;
			foreach (Type type in localisationComponentTypes)
			{
				Component[] componentsInChildren = control.GetComponentsInChildren(type, true);
				foreach (Component val in componentsInChildren)
				{
					Object.DestroyImmediate((Object)(object)val, false);
				}
			}
		}

		internal static void SetTextAutosize(Text txtCmp)
		{
			txtCmp.resizeTextMaxSize = txtCmp.fontSize;
			txtCmp.resizeTextForBestFit = true;
			txtCmp.verticalOverflow = (VerticalWrapMode)0;
			txtCmp.horizontalOverflow = (HorizontalWrapMode)0;
		}

		/// <summary>
		/// Find first control of this name under the specified category transform
		/// </summary>
		protected static Transform GetExistingControl(string categoryPath, string controlName)
		{
			GameObject val = GameObject.Find(categoryPath);
			Transform val2 = MakerInterfaceCreator.FindSubcategoryContentParent(val.transform);
			return val2.Find(controlName);
		}

		/// <summary>
		/// Called before OnCreateControl to setup the object before instantiating the control.
		/// </summary>
		protected internal abstract void Initialize();

		/// <summary>
		/// Remove the control. Called when maker is quitting.
		/// </summary>
		/// <inheritdoc />
		public virtual void Dispose()
		{
			IsDisposed = true;
		}

		internal void ThrowIfDisposed(string paramName)
		{
			if (IsDisposed)
			{
				throw new ObjectDisposedException(paramName, "A new control has to be created every time maker is started");
			}
		}

		internal virtual void CreateControl(Transform subCategoryList)
		{
			GameObject val = OnCreateControl(subCategoryList);
			((Object)val).name = ((Object)val).name + GuiApiNameAppendix;
			if (MakerAPI.InsideMaker)
			{
				LayoutElement component = val.GetComponent<LayoutElement>();
				if ((Object)(object)component != (Object)null)
				{
					component.minWidth = 300f;
				}
			}
			val.SetActive(Visible.Value);
			_controlObjects.Add(val);
		}

		/// <summary>
		/// Used by the API to actually create the custom control.
		/// Should return main GameObject of the control
		/// </summary>
		protected abstract GameObject OnCreateControl(Transform subCategoryList);
	}
	/// <summary>
	/// Custom control that draws a simple blue button.
	/// </summary>
	public class MakerButton : BaseGuiEntry
	{
		private static Transform _buttonCopy;

		/// <summary>
		/// Fired when user clicks on the button
		/// </summary>
		public ButtonClickedEvent OnClick { get; }

		/// <summary>
		/// Text displayed on the button
		/// </summary>
		public string Text { get; }

		private static Transform ButtonCopy
		{
			get
			{
				if ((Object)(object)_buttonCopy == (Object)null)
				{
					MakeCopy();
				}
				return _buttonCopy;
			}
		}

		/// <summary>
		/// Create a new custom control. Create and register it in <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" />.
		/// </summary>
		/// <param name="text">Text displayed on the button</param>
		/// <param name="category">Category the control will be created under</param>
		/// <param name="owner">Plugin that owns the control</param>
		public MakerButton(string text, MakerCategory category, BaseUnityPlugin owner)
			: base(category, owner)
		{
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			//IL_001a: Expected O, but got Unknown
			Text = text;
			OnClick = new ButtonClickedEvent();
		}

		private static void MakeCopy()
		{
			Transform existingControl = BaseGuiEntry.GetExistingControl("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsMenuTree/02_HairTop/tglBack", "grpBtn");
			_buttonCopy = Object.Instantiate<Transform>(existingControl, BaseGuiEntry.GuiCacheTransfrom, false);
			((Component)_buttonCopy).gameObject.SetActive(false);
			((Object)_buttonCopy).name = "btnCustom";
			Button componentInChildren = ((Component)_buttonCopy).GetComponentInChildren<Button>();
			((UnityEventBase)componentInChildren.onClick).RemoveAllListeners();
			((Selectable)componentInChildren).targetGraphic.raycastTarget = true;
			BaseGuiEntry.RemoveLocalisation(((Component)_buttonCopy).gameObject);
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
			if ((Object)(object)_buttonCopy == (Object)null)
			{
				MakeCopy();
			}
		}

		/// <inheritdoc />
		public override void Dispose()
		{
			((UnityEventBase)OnClick).RemoveAllListeners();
			base.Dispose();
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform subCategoryList)
		{
			//IL_0026: Unknown result type (might be due to invalid IL or missing references)
			//IL_0030: Expected O, but got Unknown
			//IL_0045: Unknown result type (might be due to invalid IL or missing references)
			Transform val = Object.Instantiate<Transform>(ButtonCopy, subCategoryList, false);
			Button componentInChildren = ((Component)val).GetComponentInChildren<Button>();
			((UnityEvent)componentInChildren.onClick).AddListener(new UnityAction(((UnityEvent)OnClick).Invoke));
			TextMeshProUGUI componentInChildren2 = ((Component)val).GetComponentInChildren<TextMeshProUGUI>();
			((TMP_Text)componentInChildren2).text = Text;
			((Graphic)componentInChildren2).color = base.TextColor;
			LayoutElement component = ((Component)val).GetComponent<LayoutElement>();
			component.flexibleWidth = 1f;
			return ((Component)val).gameObject;
		}
	}
	/// <summary>
	/// Control that allows user to change a <see cref="T:UnityEngine.Color" /> in a separate color selector window
	/// </summary>
	public class MakerColor : BaseEditableGuiEntry<Color>
	{
		private static Transform _colorCopy;

		private readonly BehaviorSubject<int> _colorBoxWidth = new BehaviorSubject<int>(276);

		/// <summary>
		/// Name of the setting
		/// </summary>
		public string SettingName { get; }

		/// <summary>
		/// If true, the color selector will allow the user to change alpha of the color.
		/// If false, no color slider is shown and alpha is always 1f.
		/// </summary>
		public bool UseAlpha { get; }

		/// <summary>
		/// Width of the color box. Can adjust this to allow for longer label text.
		/// Default width is 276 and might need to get lowered to allow longer labels.
		/// The default color boxes in accessory window are 230 wide.
		/// </summary>
		public int ColorBoxWidth
		{
			get
			{
				return _colorBoxWidth.Value;
			}
			set
			{
				_colorBoxWidth.OnNext(value);
			}
		}

		private static Transform ColorCopy
		{
			get
			{
				if ((Object)(object)_colorCopy == (Object)null)
				{
					MakeCopy();
				}
				return _colorCopy;
			}
		}

		/// <summary>
		/// Create a new custom control. Create and register it in <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" />.
		/// </summary>
		/// <param name="settingName">Text displayed next to the control</param>
		/// <param name="useAlpha">
		/// If true, the color selector will allow the user to change alpha of the color.
		/// If false, no color slider is shown and alpha is always 1f.
		/// </param>
		/// <param name="category">Category the control will be created under</param>
		/// <param name="initialValue">Color set to the control when it is created</param>
		/// <param name="owner">Plugin that owns the control</param>
		public MakerColor(string settingName, bool useAlpha, MakerCategory category, Color initialValue, BaseUnityPlugin owner)
			: base(category, initialValue, owner)
		{
			//IL_0012: Unknown result type (might be due to invalid IL or missing references)
			SettingName = settingName;
			UseAlpha = useAlpha;
		}

		private static void MakeCopy()
		{
			Transform existingControl = BaseGuiEntry.GetExistingControl("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsMenuTree/00_FaceTop/tglMole", "btnMoleColor");
			_colorCopy = Object.Instantiate<Transform>(existingControl, BaseGuiEntry.GuiCacheTransfrom, false);
			((Component)_colorCopy).gameObject.SetActive(false);
			((Object)_colorCopy).name = "btnColor";
			Button componentInChildren = ((Component)_colorCopy).GetComponentInChildren<Button>();
			((UnityEventBase)componentInChildren.onClick).RemoveAllListeners();
			((Selectable)componentInChildren).targetGraphic.raycastTarget = true;
			BaseGuiEntry.RemoveLocalisation(((Component)_colorCopy).gameObject);
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
			if ((Object)(object)_colorCopy == (Object)null)
			{
				MakeCopy();
			}
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform subCategoryList)
		{
			//IL_002f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0061: Unknown result type (might be due to invalid IL or missing references)
			//IL_0073: Unknown result type (might be due to invalid IL or missing references)
			//IL_007d: Expected O, but got Unknown
			Transform val = Object.Instantiate<Transform>(ColorCopy, subCategoryList, false);
			TextMeshProUGUI componentInChildren = ((Component)val).GetComponentInChildren<TextMeshProUGUI>();
			((TMP_Text)componentInChildren).text = SettingName;
			((Graphic)componentInChildren).color = base.TextColor;
			CvsColor cvsColor = GameObject.Find("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsColor/Top").GetComponent<CvsColor>();
			Button componentInChildren2 = ((Component)val).GetComponentInChildren<Button>();
			ConnectColorKind connectColorKind = (ConnectColorKind)SettingName.GetHashCode();
			((UnityEvent)componentInChildren2.onClick).AddListener((UnityAction)delegate
			{
				//IL_0013: Unknown result type (might be due to invalid IL or missing references)
				//IL_0019: Unknown result type (might be due to invalid IL or missing references)
				//IL_0077: Unknown result type (might be due to invalid IL or missing references)
				//IL_008a: Unknown result type (might be due to invalid IL or missing references)
				//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
				//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
				if (cvsColor.isOpen && cvsColor.connectColorKind == connectColorKind)
				{
					cvsColor.Close();
				}
				else
				{
					MethodInfo methodInfo = AccessTools.Method(typeof(CvsColor), "Setup", (Type[])null, (Type[])null);
					switch (methodInfo.GetParameters().Length)
					{
					case 5:
						methodInfo.Invoke(cvsColor, new object[5]
						{
							SettingName,
							connectColorKind,
							base.Value,
							new Action<Color>(base.SetValue),
							UseAlpha
						});
						break;
					case 6:
						methodInfo.Invoke(cvsColor, new object[6]
						{
							SettingName,
							connectColorKind,
							base.Value,
							new Action<Color>(base.SetValue),
							(Action)delegate
							{
							},
							UseAlpha
						});
						break;
					default:
						throw new InvalidOperationException("Where am I what is this help me");
					}
				}
			});
			Image previewImg = ((Component)val.Find("backrect/alpha/imgColorSample")).GetComponent<Image>();
			ObservableExtensions.Subscribe<Color>(base.BufferedValueChanged, (Action<Color>)delegate(Color c)
			{
				//IL_0006: Unknown result type (might be due to invalid IL or missing references)
				((Graphic)previewImg).color = c;
			});
			RectTransform boxRt = ((Component)val.Find("backrect")).GetComponent<RectTransform>();
			ObservableExtensions.Subscribe<int>((IObservable<int>)_colorBoxWidth, (Action<int>)delegate(int width)
			{
				//IL_0010: Unknown result type (might be due to invalid IL or missing references)
				//IL_001a: Unknown result type (might be due to invalid IL or missing references)
				boxRt.offsetMin = new Vector2((float)(width * -1), boxRt.offsetMin.y);
			});
			LayoutElement component = ((Component)val).GetComponent<LayoutElement>();
			component.flexibleWidth = 1f;
			return ((Component)val).gameObject;
		}
	}
	/// <summary>
	/// Adds a toggle to the bottom of the coordinate/clothes card load window in character maker.
	/// Use to allow user to not load data related to your mod.
	/// Use with <see cref="M:KKAPI.Maker.UI.MakerCoordinateLoadToggle.AddLoadToggle(KKAPI.Maker.UI.MakerCoordinateLoadToggle)" />
	/// </summary>
	public class MakerCoordinateLoadToggle : BaseEditableGuiEntry<bool>
	{
		private const int TotalWidth = 672;

		private static readonly int _verticalOffset;

		private static readonly List<MakerCoordinateLoadToggle> Toggles;

		private static Transform _baseToggle;

		private static GameObject _root;

		private static int _createdCount;

		private static List<RectTransform> _baseToggles;

		/// <summary>
		/// Text displayed next to the toggle
		/// </summary>
		public string Text { get; }

		/// <summary>
		/// Check if any of the custom toggles are checked
		/// </summary>
		public static bool AnyEnabled => Toggles.Any((MakerCoordinateLoadToggle x) => x.Value);

		internal static Button LoadButton { get; private set; }

		static MakerCoordinateLoadToggle()
		{
			Toggles = new List<MakerCoordinateLoadToggle>();
			_verticalOffset = (Chainloader.PluginInfos.ContainsKey("KK_ClothesLoadOption") ? 52 : 26);
		}

		/// <summary>
		/// Create a new coordinate load toggle. Create and register it in <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" /> 
		/// with <see cref="M:KKAPI.Maker.RegisterCustomControlsEvent.AddCoordinateLoadToggle(KKAPI.Maker.UI.MakerCoordinateLoadToggle)" />.
		/// </summary>
		/// <param name="text">Text displayed next to the checkbox</param>
		/// <param name="initialValue">Initial value of the toggle</param>
		public MakerCoordinateLoadToggle(string text, bool initialValue = true)
			: base((MakerCategory)null, initialValue, (BaseUnityPlugin)null)
		{
			Text = text;
		}

		internal static void CreateCustomToggles()
		{
			//IL_0072: Unknown result type (might be due to invalid IL or missing references)
			//IL_008c: Unknown result type (might be due to invalid IL or missing references)
			//IL_009a: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
			foreach (MakerCoordinateLoadToggle toggle in Toggles)
			{
				toggle.CreateControl(_root.transform);
			}
			int num = 672 / (_baseToggles.Count + Toggles.Count);
			for (int i = 0; i < _baseToggles.Count; i++)
			{
				RectTransform val = _baseToggles[i];
				((Transform)val).localPosition = new Vector3(_baseToggle.localPosition.x + (float)(num * i), (float)_verticalOffset, 0f);
				val.offsetMax = new Vector2(val.offsetMin.x + (float)num, val.offsetMin.y + 26f);
				((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(FixLayout(val));
			}
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform loadBoxTransform)
		{
			//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
			//IL_010c: Unknown result type (might be due to invalid IL or missing references)
			//IL_011c: Unknown result type (might be due to invalid IL or missing references)
			Transform val = Object.Instantiate<Transform>(_baseToggle, _root.transform);
			((Object)val).name = "tglItem";
			BaseGuiEntry.RemoveLocalisation(((Component)val).gameObject);
			Toggle tgl = ((Component)val).GetComponentInChildren<Toggle>();
			((UnityEvent<bool>)(object)tgl.onValueChanged).AddListener((UnityAction<bool>)base.SetValue);
			ObservableExtensions.Subscribe<bool>(base.BufferedValueChanged, (Action<bool>)delegate(bool b)
			{
				tgl.isOn = b;
			});
			((Graphic)((Selectable)tgl).image).raycastTarget = true;
			tgl.graphic.raycastTarget = true;
			TextMeshProUGUI componentInChildren = ((Component)val).GetComponentInChildren<TextMeshProUGUI>();
			((TMP_Text)componentInChildren).text = Text;
			int num = 672 / (_baseToggles.Count + Toggles.Count);
			RectTransform component = ((Component)val).GetComponent<RectTransform>();
			((Transform)component).localPosition = new Vector3(_baseToggle.localPosition.x + (float)(num * _createdCount), (float)_verticalOffset, 0f);
			component.offsetMax = new Vector2(component.offsetMin.x + (float)num, component.offsetMin.y + 26f);
			((Component)val).gameObject.SetActive(true);
			_createdCount++;
			((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(FixLayout(component));
			return ((Component)val).gameObject;
		}

		private static IEnumerator FixLayout(RectTransform rt)
		{
			yield return (object)new WaitUntil((Func<bool>)(() => (Object)(object)rt == (Object)null || ((Component)rt).gameObject.activeInHierarchy));
			yield return null;
			((Behaviour)((Component)rt).GetComponent<HorizontalLayoutGroup>()).enabled = true;
			LayoutRebuilder.MarkLayoutForRebuild(rt);
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
		}

		internal static MakerCoordinateLoadToggle AddLoadToggle(MakerCoordinateLoadToggle toggle)
		{
			if (toggle == null)
			{
				throw new ArgumentNullException("toggle");
			}
			toggle.ThrowIfDisposed("toggle");
			Toggles.Add(toggle);
			return toggle;
		}

		internal static void Reset()
		{
			foreach (MakerCoordinateLoadToggle toggle in Toggles)
			{
				toggle.Dispose();
			}
			Toggles.Clear();
			_createdCount = 0;
			LoadButton = null;
		}

		internal static void Setup()
		{
			Reset();
			_root = GetRootObject();
			_baseToggles = MakerLoadToggle.GetBaseToggles(_root.transform);
			_createdCount = _baseToggles.Count;
			_baseToggle = (Transform)(object)_baseToggles[0];
			LoadButton = ((Component)_root.transform.parent.Find("btnLoad")).GetComponent<Button>();
		}

		private static GameObject GetRootObject()
		{
			return GameObject.Find("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsMenuTree/06_SystemTop/cosFileControl/charaFileWindow/WinRect/CoordinateLoad/Select");
		}
	}
	/// <summary>
	/// Custom control that draws a dropdown list
	/// </summary>
	public class MakerDropdown : BaseEditableGuiEntry<int>
	{
		private static Transform _dropdownCopy;

		/// <summary>
		/// List of all options in the dropdown
		/// </summary>
		public string[] Options { get; }

		/// <summary>
		/// Name displayed next to the dropdown
		/// </summary>
		public string SettingName { get; }

		private static Transform DropdownCopy
		{
			get
			{
				if ((Object)(object)_dropdownCopy == (Object)null)
				{
					MakeCopy();
				}
				return _dropdownCopy;
			}
		}

		/// <summary>
		/// Create a new custom control. Create and register it in <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" />.
		/// </summary>
		/// <param name="settingName">Text displayed next to the dropdown</param>
		/// <param name="options">Items for the dropdown menu</param>
		/// <param name="category">Category the control will be created under</param>
		/// <param name="initialValue">Initially selected item in the dropdown menu</param>
		/// <param name="owner">Plugin that owns the control</param>
		public MakerDropdown(string settingName, string[] options, MakerCategory category, int initialValue, BaseUnityPlugin owner)
			: base(category, initialValue, owner)
		{
			SettingName = settingName;
			Options = options;
		}

		private static void MakeCopy()
		{
			//IL_0071: Unknown result type (might be due to invalid IL or missing references)
			Transform existingControl = BaseGuiEntry.GetExistingControl("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsMenuTree/06_SystemTop/tglVisualSettings", "ddRampG");
			_dropdownCopy = Object.Instantiate<Transform>(existingControl, BaseGuiEntry.GuiCacheTransfrom, false);
			((Component)_dropdownCopy).gameObject.SetActive(false);
			((Object)_dropdownCopy).name = "ddList";
			TMP_Dropdown componentInChildren = ((Component)_dropdownCopy).GetComponentInChildren<TMP_Dropdown>();
			((UnityEventBase)componentInChildren.onValueChanged).RemoveAllListeners();
			componentInChildren.ClearOptions();
			((Component)componentInChildren.template).GetComponent<RectTransform>().sizeDelta = new Vector2(0f, 540f);
			Image[] componentsInChildren = ((Component)componentInChildren).GetComponentsInChildren<Image>(true);
			foreach (Image val in componentsInChildren)
			{
				((Graphic)val).raycastTarget = true;
			}
			BaseGuiEntry.RemoveLocalisation(((Component)_dropdownCopy).gameObject);
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
			if ((Object)(object)_dropdownCopy == (Object)null)
			{
				MakeCopy();
			}
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform subCategoryList)
		{
			//IL_0032: Unknown result type (might be due to invalid IL or missing references)
			Transform val = Object.Instantiate<Transform>(DropdownCopy, subCategoryList, false);
			TextMeshProUGUI component = ((Component)val.Find("textKindTitle")).GetComponent<TextMeshProUGUI>();
			((TMP_Text)component).text = SettingName;
			((Graphic)component).color = base.TextColor;
			TMP_Dropdown dropdown = ((Component)val).GetComponentInChildren<TMP_Dropdown>();
			dropdown.options.AddRange(((IEnumerable<string>)Options).Select((Func<string, OptionData>)((string x) => new OptionData(x))));
			((UnityEvent<int>)(object)dropdown.onValueChanged).AddListener((UnityAction<int>)base.SetValue);
			ObservableExtensions.Subscribe<int>(base.BufferedValueChanged, (Action<int>)delegate(int i)
			{
				dropdown.value = i;
			});
			if (base.Value == dropdown.value)
			{
				dropdown.RefreshShownValue();
				SetValue(dropdown.value);
			}
			LayoutElement component2 = ((Component)val).GetComponent<LayoutElement>();
			component2.flexibleWidth = 1f;
			return ((Component)val).gameObject;
		}
	}
	/// <summary>
	/// Custom control that displays a texture in a small preview thumbnail
	/// </summary>
	public class MakerImage : BaseGuiEntry
	{
		private readonly BehaviorSubject<Texture> _texture;

		private int _width = 100;

		private int _height = 100;

		/// <summary>
		/// Texture to display in the preview
		/// </summary>
		public Texture Texture
		{
			get
			{
				return _texture.Value;
			}
			set
			{
				_texture.OnNext(value);
			}
		}

		/// <summary>
		/// Width of the texture preview
		/// </summary>
		public int Width
		{
			get
			{
				return _width;
			}
			set
			{
				_width = value;
				_texture.OnNext(_texture.Value);
			}
		}

		/// <summary>
		/// Height of the texture preview
		/// </summary>
		public int Height
		{
			get
			{
				return _height;
			}
			set
			{
				_height = value;
				_texture.OnNext(_texture.Value);
			}
		}

		/// <summary>
		/// Create a new custom control. Create and register it in <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" />.
		/// </summary>
		/// <param name="texture">Texture to be displayed in the image box. Can be null for empty.</param>
		/// <param name="category">Category the control will be created under</param>
		/// <param name="owner">Plugin that owns the control</param>
		public MakerImage(Texture texture, MakerCategory category, BaseUnityPlugin owner)
			: base(category, owner)
		{
			_texture = new BehaviorSubject<Texture>(texture);
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform subCategoryList)
		{
			//IL_0032: Unknown result type (might be due to invalid IL or missing references)
			//IL_0038: Expected O, but got Unknown
			//IL_008d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0093: Expected O, but got Unknown
			GameObject val = new GameObject("image", new Type[2]
			{
				typeof(RectTransform),
				typeof(LayoutElement)
			});
			val.transform.SetParent(subCategoryList, false);
			val.layer = 5;
			LayoutElement le = val.GetComponent<LayoutElement>();
			le.minWidth = 456f;
			GameObject val2 = new GameObject("img", new Type[2]
			{
				typeof(RectTransform),
				typeof(CanvasRenderer)
			});
			val2.transform.SetParent(val.transform, false);
			val2.layer = 5;
			RawImage i = val2.AddComponent<RawImage>();
			RectTransform irt = val2.GetComponent<RectTransform>();
			ObservableExtensions.Subscribe<Texture>((IObservable<Texture>)_texture, (Action<Texture>)delegate(Texture texture)
			{
				//IL_0054: Unknown result type (might be due to invalid IL or missing references)
				//IL_0088: Unknown result type (might be due to invalid IL or missing references)
				i.texture = texture;
				le.minHeight = Height + 30;
				irt.offsetMin = new Vector2((float)(-1 * Width) / 2f, (float)(-1 * Height) / 2f);
				irt.offsetMax = new Vector2((float)Width / 2f, (float)Height / 2f);
				((Behaviour)le).enabled = false;
				((Behaviour)le).enabled = true;
			});
			return val;
		}
	}
	/// <summary>
	/// Adds a toggle to the bottom of the character card load window in character maker.
	/// Use to allow user to not load data related to your mod.
	/// Use with <see cref="M:KKAPI.Maker.UI.MakerLoadToggle.AddLoadToggle(KKAPI.Maker.UI.MakerLoadToggle)" />
	/// </summary>
	public class MakerLoadToggle : BaseEditableGuiEntry<bool>
	{
		private const int TotalWidth = 647;

		private static readonly List<MakerLoadToggle> Toggles = new List<MakerLoadToggle>();

		private static Transform _baseToggle;

		private static GameObject _root;

		private static int _createdCount;

		/// <summary>
		/// Text displayed next to the toggle
		/// </summary>
		public string Text { get; }

		/// <summary>
		/// Check if any of the custom toggles are checked
		/// </summary>
		public static bool AnyEnabled => Toggles.Any((MakerLoadToggle x) => x.Value);

		internal static Button LoadButton { get; private set; }

		/// <summary>
		/// Create a new load toggle. Create and register it in <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" /> 
		/// with <see cref="M:KKAPI.Maker.RegisterCustomControlsEvent.AddLoadToggle(KKAPI.Maker.UI.MakerLoadToggle)" />.
		/// </summary>
		/// <param name="text">Text displayed next to the checkbox</param>
		/// <param name="initialValue">Initial value of the toggle</param>
		public MakerLoadToggle(string text, bool initialValue = true)
			: base((MakerCategory)null, initialValue, (BaseUnityPlugin)null)
		{
			Text = text;
		}

		internal static void CreateCustomToggles()
		{
			foreach (MakerLoadToggle toggle in Toggles)
			{
				toggle.CreateControl(_root.transform);
			}
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform loadBoxTransform)
		{
			//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00de: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
			//IL_00fb: Unknown result type (might be due to invalid IL or missing references)
			//IL_010b: Unknown result type (might be due to invalid IL or missing references)
			Transform val = Object.Instantiate<Transform>(_baseToggle, _root.transform);
			((Object)val).name = "tglItem";
			BaseGuiEntry.RemoveLocalisation(((Component)val).gameObject);
			Toggle tgl = ((Component)val).GetComponentInChildren<Toggle>();
			((UnityEvent<bool>)(object)tgl.onValueChanged).AddListener((UnityAction<bool>)base.SetValue);
			ObservableExtensions.Subscribe<bool>(base.BufferedValueChanged, (Action<bool>)delegate(bool b)
			{
				tgl.isOn = b;
			});
			((Graphic)((Selectable)tgl).image).raycastTarget = true;
			tgl.graphic.raycastTarget = true;
			TextMeshProUGUI componentInChildren = ((Component)val).GetComponentInChildren<TextMeshProUGUI>();
			((TMP_Text)componentInChildren).text = Text;
			int num = 647 / Toggles.Count;
			RectTransform component = ((Component)val).GetComponent<RectTransform>();
			((Transform)component).localPosition = new Vector3(_baseToggle.localPosition.x + (float)(num * _createdCount), 26f);
			component.offsetMax = new Vector2(component.offsetMin.x + (float)num, component.offsetMin.y + 26f);
			((Component)val).gameObject.SetActive(true);
			_createdCount++;
			((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(FixLayout(component));
			return ((Component)val).gameObject;
		}

		private static IEnumerator FixLayout(RectTransform rt)
		{
			yield return (object)new WaitUntil((Func<bool>)(() => !Object.op_Implicit((Object)(object)rt) || ((Component)rt).gameObject.activeInHierarchy));
			if (Object.op_Implicit((Object)(object)rt))
			{
				yield return null;
				((Behaviour)((Component)rt).GetComponent<HorizontalLayoutGroup>()).enabled = true;
				LayoutRebuilder.MarkLayoutForRebuild(rt);
			}
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
		}

		internal static MakerLoadToggle AddLoadToggle(MakerLoadToggle toggle)
		{
			if (toggle == null)
			{
				throw new ArgumentNullException("toggle");
			}
			toggle.ThrowIfDisposed("toggle");
			Toggles.Add(toggle);
			return toggle;
		}

		internal static void Reset()
		{
			foreach (MakerLoadToggle toggle in Toggles)
			{
				toggle.Dispose();
			}
			Toggles.Clear();
			_createdCount = 0;
			LoadButton = null;
		}

		internal static void Setup()
		{
			//IL_004e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0068: Unknown result type (might be due to invalid IL or missing references)
			//IL_0076: Unknown result type (might be due to invalid IL or missing references)
			//IL_0085: Unknown result type (might be due to invalid IL or missing references)
			//IL_0095: Unknown result type (might be due to invalid IL or missing references)
			//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
			//IL_00f5: Expected O, but got Unknown
			//IL_011c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0126: Expected O, but got Unknown
			//IL_0136: Unknown result type (might be due to invalid IL or missing references)
			//IL_0150: Unknown result type (might be due to invalid IL or missing references)
			Reset();
			_root = GetRootObject();
			List<RectTransform> baseToggles = GetBaseToggles(_root.transform);
			_baseToggle = (Transform)(object)baseToggles[0];
			int num = 647 / baseToggles.Count;
			for (int i = 0; i < baseToggles.Count; i++)
			{
				RectTransform val = baseToggles[i];
				((Transform)val).localPosition = new Vector3(_baseToggle.localPosition.x + (float)(num * i), 52f, 0f);
				val.offsetMax = new Vector2(val.offsetMin.x + (float)num, val.offsetMin.y + 26f);
				((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(FixLayout(val));
			}
			Transform val2 = _root.transform.Find("btnAllOn");
			((UnityEvent)((Component)val2).GetComponentInChildren<Button>().onClick).AddListener(new UnityAction(OnAllOn));
			Transform val3 = _root.transform.Find("btnAllOff");
			((UnityEvent)((Component)val3).GetComponentInChildren<Button>().onClick).AddListener(new UnityAction(OnAllOff));
			((Component)val2).GetComponent<RectTransform>().sizeDelta = new Vector2(82f, 24f);
			((Component)val3).GetComponent<RectTransform>().sizeDelta = new Vector2(82f, 24f);
			LoadButton = ((Component)_root.transform.parent.Find("btnLoad")).GetComponent<Button>();
		}

		internal static List<RectTransform> GetBaseToggles(Transform root)
		{
			List<RectTransform> list = new List<RectTransform>();
			foreach (Transform item in ((IEnumerable)((Component)root).transform).Cast<Transform>().ToList())
			{
				if (!((Component)item).gameObject.activeSelf)
				{
					continue;
				}
				if (((Object)item).name.StartsWith("tglHeader"))
				{
					foreach (Transform item2 in ((IEnumerable)item).Cast<Transform>().ToList())
					{
						item2.SetParent(((Component)root).transform, false);
						list.Add(((Component)item2).GetComponent<RectTransform>());
					}
				}
				else if (((Object)item).name.StartsWith("tglItem"))
				{
					list.Add(((Component)item).GetComponent<RectTransform>());
				}
			}
			return list;
		}

		private static GameObject GetRootObject()
		{
			return GameObject.Find("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsMenuTree/06_SystemTop/charaFileControl/charaFileWindow/WinRect/CharaLoad/Select");
		}

		private static void OnAllOff()
		{
			foreach (MakerLoadToggle toggle in Toggles)
			{
				if (toggle != null)
				{
					toggle.Value = false;
				}
			}
		}

		private static void OnAllOn()
		{
			foreach (MakerLoadToggle toggle in Toggles)
			{
				if (toggle != null)
				{
					toggle.Value = true;
				}
			}
		}
	}
	/// <summary>
	/// Custom control that displays multiple radio buttons
	/// </summary>
	public class MakerRadioButtons : BaseEditableGuiEntry<int>
	{
		private readonly string _settingName;

		private readonly string[] _buttons;

		private static Transform _radioCopy;

		/// <summary>
		/// Objects of all of the radio buttons
		/// </summary>
		public ReadOnlyCollection<Toggle> Buttons { get; private set; }

		/// <summary>
		/// How many buttons to show in a each row. By default show all buttons in a single row.
		/// If set to 3, 3 buttons will be shown in a row, then the next 3 buttons will be shown in a row below, and so on.
		/// </summary>
		public int ColumnCount { get; set; } = 9999;

		private static Transform RadioCopy
		{
			get
			{
				if ((Object)(object)_radioCopy == (Object)null)
				{
					MakeCopy();
				}
				return _radioCopy;
			}
		}

		/// <summary>
		/// Create a new custom control. Create and register it in <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" />.
		/// </summary>
		/// <param name="settingName">Text displayed next to the buttons</param>
		/// <param name="category">Category the control will be created under</param>
		/// <param name="owner">Plugin that owns the control</param>
		/// <param name="buttons">Names of the radio buttons. Need at least 2 buttons.</param>
		public MakerRadioButtons(MakerCategory category, BaseUnityPlugin owner, string settingName, params string[] buttons)
			: this(category, owner, settingName, 0, buttons)
		{
		}

		/// <summary>
		/// Create a new custom control. Create and register it in <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" />.
		/// </summary>
		/// <param name="settingName">Text displayed next to the buttons</param>
		/// <param name="category">Category the control will be created under</param>
		/// <param name="owner">Plugin that owns the control</param>
		/// <param name="initialValue">Initial value of the control</param>
		/// <param name="buttons">Names of the radio buttons. Need at least 2 buttons.</param>
		public MakerRadioButtons(MakerCategory category, BaseUnityPlugin owner, string settingName, int initialValue, params string[] buttons)
			: base(category, initialValue, owner)
		{
			if (buttons.Length < 2)
			{
				throw new ArgumentException("Need at least two buttons.", "buttons");
			}
			_settingName = settingName;
			_buttons = buttons;
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
			if ((Object)(object)_radioCopy == (Object)null)
			{
				MakeCopy();
			}
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform subCategoryList)
		{
			//IL_0053: Unknown result type (might be due to invalid IL or missing references)
			//IL_0168: Unknown result type (might be due to invalid IL or missing references)
			//IL_0186: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
			//IL_01c2: Unknown result type (might be due to invalid IL or missing references)
			Transform tr = Object.Instantiate<Transform>(RadioCopy, subCategoryList, false);
			((Object)tr).name = "rb";
			TextMeshProUGUI component = ((Component)tr.Find("textTglTitle")).GetComponent<TextMeshProUGUI>();
			((TMP_Text)component).text = _settingName;
			((Graphic)component).color = base.TextColor;
			Transform sourceToggle = tr.Find("rb00");
			Buttons = (from x in ((IEnumerable<string>)_buttons).Select((Func<string, int, Transform>)delegate(string x, int i)
				{
					if (i == 0)
					{
						return sourceToggle;
					}
					Transform val2 = Object.Instantiate<Transform>(sourceToggle, tr, false);
					((Object)val2).name = "rb0" + i;
					return val2;
				})
				select ((Component)x).GetComponent<Toggle>()).ToList().AsReadOnly();
			int num = 280 / Mathf.Min(Buttons.Count, ColumnCount);
			int num2 = Mathf.CeilToInt((float)Buttons.Count / (float)ColumnCount);
			((Component)tr).GetComponent<LayoutElement>().minHeight = 40 * num2;
			int num3 = 0;
			for (int num4 = 0; num4 < num2; num4++)
			{
				for (int num5 = 0; num5 < ColumnCount; num5++)
				{
					if (num3 >= Buttons.Count)
					{
						break;
					}
					Toggle val = Buttons[num3];
					RectTransform component2 = ((Component)val).GetComponent<RectTransform>();
					component2.offsetMin = new Vector2((float)(num * num5 - 280), 8f);
					component2.offsetMax = new Vector2((float)(num * (num5 + 1) - 280), -8f);
					component2.anchorMax = new Vector2(1f, 1f - (float)num4 / (float)num2);
					component2.anchorMin = new Vector2(1f, 1f - (float)(num4 + 1) / (float)num2);
					((TMP_Text)((Component)val).GetComponentInChildren<TextMeshProUGUI>()).text = _buttons[num3];
					int indexCopy = num3;
					((UnityEvent<bool>)(object)val.onValueChanged).AddListener((UnityAction<bool>)delegate(bool a)
					{
						if (a || indexCopy == base.Value)
						{
							SetValue(indexCopy);
						}
					});
					num3++;
				}
			}
			KoikatuAPI.Assert(num3 >= Buttons.Count, "Didn't loop over all radio buttons, only " + num3);
			ObservableExtensions.Subscribe<int>(base.BufferedValueChanged, (Action<int>)delegate(int i)
			{
				for (int j = 0; j < Buttons.Count; j++)
				{
					Toggle val2 = Buttons[j];
					val2.isOn = j == i;
				}
			});
			LayoutElement component3 = ((Component)tr).GetComponent<LayoutElement>();
			component3.flexibleWidth = 1f;
			return ((Component)tr).gameObject;
		}

		private static void MakeCopy()
		{
			Transform existingControl = BaseGuiEntry.GetExistingControl("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsMenuTree/00_FaceTop/tglEye02", "rbEyeSettingType");
			_radioCopy = Object.Instantiate<Transform>(existingControl, BaseGuiEntry.GuiCacheTransfrom, false);
			((Component)_radioCopy).gameObject.SetActive(false);
			((Object)_radioCopy).name = "rbSide";
			Object.DestroyImmediate((Object)(object)((Component)_radioCopy).GetComponent<ToggleGroup>());
			Toggle[] componentsInChildren = ((Component)_radioCopy).GetComponentsInChildren<Toggle>();
			foreach (Toggle val in componentsInChildren)
			{
				((UnityEventBase)val.onValueChanged).RemoveAllListeners();
				string text = "rb" + ((Object)((Component)val).gameObject).name.Substring(8);
				if (text == "rb00")
				{
					((Graphic)((Selectable)val).image).raycastTarget = true;
					val.graphic.raycastTarget = true;
					((Object)((Component)val).gameObject).name = text;
				}
				else
				{
					Object.Destroy((Object)(object)((Component)val).gameObject);
				}
			}
			BaseGuiEntry.RemoveLocalisation(((Component)_radioCopy).gameObject);
		}
	}
	/// <summary>
	/// Custom control that draws a simple horizontal separator
	/// </summary>
	public class MakerSeparator : BaseGuiEntry
	{
		private static Transform _sourceSeparator;

		private static Transform SourceSeparator
		{
			get
			{
				if ((Object)(object)_sourceSeparator == (Object)null)
				{
					MakeCopy();
				}
				return _sourceSeparator;
			}
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform subCategoryList)
		{
			Transform val = Object.Instantiate<Transform>(SourceSeparator, subCategoryList, false);
			((Object)val).name = "Separate";
			return ((Component)val).gameObject;
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
			if ((Object)(object)_sourceSeparator == (Object)null)
			{
				MakeCopy();
			}
		}

		private static void MakeCopy()
		{
			_sourceSeparator = ((Component)BaseGuiEntry.GetExistingControl("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsMenuTree/00_FaceTop/tglAll", "Separate")).transform;
			LayoutElement component = ((Component)_sourceSeparator).GetComponent<LayoutElement>();
			component.flexibleWidth = 1f;
		}

		/// <summary>
		/// Create a new custom control. Create and register it in <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" />.
		/// </summary>
		/// <param name="category">Category the control will be created under</param>
		/// <param name="owner">Plugin that owns the control</param>
		public MakerSeparator(MakerCategory category, BaseUnityPlugin owner)
			: base(category, owner)
		{
		}
	}
	/// <summary>
	/// Custom control that draws a slider and a text box (both are used to edit the same value)
	/// </summary>
	public class MakerSlider : BaseEditableGuiEntry<float>
	{
		private static Transform _sliderCopy;

		private readonly string _settingName;

		private readonly float _maxValue;

		private readonly float _minValue;

		/// <summary>
		/// Value used when user presses the Reset button.
		/// </summary>
		public float DefaultValue { get; set; }

		/// <summary>
		/// Custom converter from text in the textbox to the slider value.
		/// If not set, <code>float.Parse(txt) / 100f</code> is used.
		/// You may need to also change <see cref="P:KKAPI.Maker.UI.MakerSlider.ValueToString" /> and <see cref="P:KKAPI.Maker.UI.MakerSlider.MouseScrollValueChange" /> if you set this.
		/// </summary>
		public Func<string, float> StringToValue { get; set; }

		/// <summary>
		/// Custom converter from the slider value to what's displayed in the textbox.
		/// If not set, <code>Mathf.RoundToInt(f * 100).ToString()</code> is used.
		/// You may need to also change <see cref="P:KKAPI.Maker.UI.MakerSlider.StringToValue" /> and <see cref="P:KKAPI.Maker.UI.MakerSlider.MouseScrollValueChange" /> if you set this.
		/// </summary>
		public Func<float, string> ValueToString { get; set; }

		/// <summary>
		/// Override for the default mouse scroll behaviour. It should return a value that should be added to the slider value (will be clamped, can be negative).
		/// The Vector2 parameter is the mouse scroll delta. Most mice only use the Y scroll value. Delta can be negative and larger than 1.
		/// If not set, the slider value will be changed based on the slider range (1% of log10 of the max value per vertical mouse wheel tick).
		/// </summary>
		public Func<Vector2, float> MouseScrollValueChange { get; set; }

		/// <summary>
		/// Use integers instead of floats
		/// </summary>
		public bool WholeNumbers { get; set; }

		private static Transform SliderCopy
		{
			get
			{
				if ((Object)(object)_sliderCopy == (Object)null)
				{
					MakeCopy();
				}
				return _sliderCopy;
			}
		}

		/// <summary>
		/// Create a new custom control. Create and register it in <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" />.
		/// </summary>
		/// <param name="settingName">Text displayed next to the slider</param>
		/// <param name="category">Category the control will be created under</param>
		/// <param name="owner">Plugin that owns the control</param>
		/// <param name="minValue">Lowest allowed value (inclusive)</param>
		/// <param name="maxValue">Highest allowed value (inclusive)</param>
		/// <param name="defaultValue">Value the slider will be set to after creation</param>
		public MakerSlider(MakerCategory category, string settingName, float minValue, float maxValue, float defaultValue, BaseUnityPlugin owner)
			: base(category, defaultValue, owner)
		{
			_settingName = settingName;
			_minValue = minValue;
			_maxValue = maxValue;
			DefaultValue = defaultValue;
		}

		private static void MakeCopy()
		{
			Transform existingControl = BaseGuiEntry.GetExistingControl("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsMenuTree/00_FaceTop/tglAll", "sldTemp");
			_sliderCopy = Object.Instantiate<Transform>(existingControl, BaseGuiEntry.GuiCacheTransfrom, false);
			((Component)_sliderCopy).gameObject.SetActive(false);
			((Object)_sliderCopy).name = "sldTemp";
			Slider component = ((Component)_sliderCopy.Find("Slider")).GetComponent<Slider>();
			((UnityEventBase)component.onValueChanged).RemoveAllListeners();
			TMP_InputField component2 = ((Component)_sliderCopy.Find("InputField")).GetComponent<TMP_InputField>();
			((UnityEventBase)component2.onValueChanged).RemoveAllListeners();
			((UnityEventBase)component2.onSubmit).RemoveAllListeners();
			((UnityEventBase)component2.onEndEdit).RemoveAllListeners();
			Button component3 = ((Component)_sliderCopy.Find("btnReset")).GetComponent<Button>();
			((UnityEventBase)component3.onClick).RemoveAllListeners();
			Image[] componentsInChildren = ((Component)_sliderCopy).GetComponentsInChildren<Image>();
			foreach (Image val in componentsInChildren)
			{
				((Graphic)val).raycastTarget = true;
			}
			BaseGuiEntry.RemoveLocalisation(((Component)_sliderCopy).gameObject);
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
			if ((Object)(object)_sliderCopy == (Object)null)
			{
				MakeCopy();
			}
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform subCategoryList)
		{
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_0180: Unknown result type (might be due to invalid IL or missing references)
			//IL_018a: Expected O, but got Unknown
			Transform val = Object.Instantiate<Transform>(SliderCopy, subCategoryList, false);
			((Object)val).name = "sldTemp";
			TextMeshProUGUI component = ((Component)val.Find("textShape")).GetComponent<TextMeshProUGUI>();
			((TMP_Text)component).text = _settingName;
			((Graphic)component).color = base.TextColor;
			Slider slider = ((Component)val.Find("Slider")).GetComponent<Slider>();
			slider.minValue = _minValue;
			slider.maxValue = _maxValue;
			slider.wholeNumbers = WholeNumbers;
			((UnityEvent<float>)(object)slider.onValueChanged).AddListener((UnityAction<float>)base.SetValue);
			slider.value = DefaultValue;
			ObservableExtensions.Subscribe<PointerEventData>(((Component)slider).GetComponent<ObservableScrollTrigger>().OnScrollAsObservable(), (Action<PointerEventData>)delegate(PointerEventData data)
			{
				//IL_0079: Unknown result type (might be due to invalid IL or missing references)
				//IL_0019: Unknown result type (might be due to invalid IL or missing references)
				if (MouseScrollValueChange != null)
				{
					float num = MouseScrollValueChange(data.scrollDelta);
					Slider obj = slider;
					obj.value += num;
				}
				else
				{
					float num2 = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(Mathf.Max(Mathf.Abs(slider.minValue), Mathf.Abs(slider.maxValue)) / 100f)));
					float y = data.scrollDelta.y;
					if (y < 0f)
					{
						Slider obj2 = slider;
						obj2.value += num2;
					}
					else if (y > 0f)
					{
						Slider obj3 = slider;
						obj3.value -= num2;
					}
				}
			});
			TMP_InputField inputField = ((Component)val.Find("InputField")).GetComponent<TMP_InputField>();
			if (MakerAPI.InsideMaker)
			{
				Singleton<CustomBase>.Instance.lstTmpInputField.Add(inputField);
			}
			InputField(DefaultValue, inputField);
			((UnityEvent<string>)(object)inputField.onEndEdit).AddListener((UnityAction<string>)delegate(string txt)
			{
				try
				{
					float num = StringToValue?.Invoke(txt) ?? (float.Parse(txt) / 100f);
					slider.value = Mathf.Clamp(num, slider.minValue, slider.maxValue);
				}
				catch
				{
				}
			});
			((UnityEvent<float>)(object)slider.onValueChanged).AddListener((UnityAction<float>)delegate(float f)
			{
				InputField(f, inputField);
			});
			Button component2 = ((Component)val.Find("btnReset")).GetComponent<Button>();
			((UnityEvent)component2.onClick).AddListener((UnityAction)delegate
			{
				slider.value = DefaultValue;
			});
			ObservableExtensions.Subscribe<float>(base.BufferedValueChanged, (Action<float>)delegate(float f)
			{
				slider.value = f;
			});
			LayoutElement component3 = ((Component)val).GetComponent<LayoutElement>();
			component3.flexibleWidth = 1f;
			return ((Component)val).gameObject;
		}

		private void InputField(float f, TMP_InputField inputField)
		{
			if (ValueToString != null)
			{
				inputField.text = ValueToString(f);
			}
			else if (WholeNumbers)
			{
				inputField.text = f.ToString();
			}
			else
			{
				inputField.text = Mathf.RoundToInt(f * 100f).ToString();
			}
		}
	}
	/// <summary>
	/// Custom control that displays a simple text
	/// </summary>
	public class MakerText : BaseGuiEntry
	{
		private static Transform _textCopy;

		private string _text;

		private TextMeshProUGUI _instance;

		/// <summary>
		/// Light gray color best used for text explaining another setting
		/// </summary>
		public static Color ExplanationGray => new Color(0.7f, 0.7f, 0.7f);

		/// <summary>
		/// Displayed text
		/// </summary>
		public string Text
		{
			get
			{
				return _text;
			}
			set
			{
				_text = value;
				if ((Object)(object)_instance != (Object)null)
				{
					((TMP_Text)_instance).text = value;
				}
			}
		}

		private static Transform TextCopy
		{
			get
			{
				if ((Object)(object)_textCopy == (Object)null)
				{
					MakeCopy();
				}
				return _textCopy;
			}
		}

		/// <summary>
		/// Create a new custom control. Create and register it in <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" />.
		/// </summary>
		/// <param name="text">Displayed text</param>
		/// <param name="category">Category the control will be created under</param>
		/// <param name="owner">Plugin that owns the control</param>
		public MakerText(string text, MakerCategory category, BaseUnityPlugin owner)
			: base(category, owner)
		{
			Text = text;
		}

		private static void MakeCopy()
		{
			Transform existingControl = BaseGuiEntry.GetExistingControl("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsMenuTree/06_SystemTop/tglVisualSettings", "txtExplanation");
			_textCopy = Object.Instantiate<Transform>(existingControl, BaseGuiEntry.GuiCacheTransfrom, false);
			((Component)_textCopy).gameObject.SetActive(false);
			((Object)_textCopy).name = "txtCustom";
			BaseGuiEntry.RemoveLocalisation(((Component)_textCopy).gameObject);
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
			if ((Object)(object)_textCopy == (Object)null)
			{
				MakeCopy();
			}
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform subCategoryList)
		{
			//IL_0031: Unknown result type (might be due to invalid IL or missing references)
			Transform val = Object.Instantiate<Transform>(TextCopy, subCategoryList, false);
			_instance = ((Component)val).GetComponentInChildren<TextMeshProUGUI>();
			((TMP_Text)_instance).text = Text;
			((Graphic)_instance).color = base.TextColor;
			LayoutElement component = ((Component)val).GetComponent<LayoutElement>();
			component.flexibleWidth = 1f;
			return ((Component)val).gameObject;
		}
	}
	/// <summary>
	/// Custom control that draws a single-line text box.
	/// </summary>
	public class MakerTextbox : BaseEditableGuiEntry<string>
	{
		private static Transform _textboxCopy;

		private readonly string _settingName;

		/// <summary>
		/// Value used when user presses the Reset button.
		/// </summary>
		public string DefaultValue { get; set; }

		/// <summary>
		/// Type of content filtering to do on the input.
		/// </summary>
		public ContentType ContentType { get; set; }

		/// <summary>
		/// Maximum number of characters, about 22 are visible at once.
		/// </summary>
		public int CharacterLimit { get; set; } = 200;

		private static Transform TextboxCopy
		{
			get
			{
				if ((Object)(object)_textboxCopy == (Object)null)
				{
					MakeCopy();
				}
				return _textboxCopy;
			}
		}

		/// <summary>
		/// Create a new custom control. Create and register it in <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" />.
		/// </summary>
		/// <param name="settingName">Text displayed next to the slider</param>
		/// <param name="category">Category the control will be created under</param>
		/// <param name="owner">Plugin that owns the control</param>
		/// <param name="defaultValue">Value the textbox will be set to after creation</param>
		public MakerTextbox(MakerCategory category, string settingName, string defaultValue, BaseUnityPlugin owner)
			: base(category, defaultValue, owner)
		{
			_settingName = settingName;
			DefaultValue = defaultValue;
		}

		private static void MakeCopy()
		{
			//IL_007d: Unknown result type (might be due to invalid IL or missing references)
			Transform existingControl = BaseGuiEntry.GetExistingControl("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsMenuTree/00_FaceTop/tglAll", "sldTemp");
			_textboxCopy = Object.Instantiate<Transform>(existingControl, BaseGuiEntry.GuiCacheTransfrom, false);
			((Component)_textboxCopy).gameObject.SetActive(false);
			((Object)_textboxCopy).name = "textboxTemp";
			GameObject gameObject = ((Component)_textboxCopy.Find("Slider")).gameObject;
			Object.Destroy((Object)(object)gameObject);
			Transform val = _textboxCopy.Find("InputField");
			RectTransform component = ((Component)val).GetComponent<RectTransform>();
			component.offsetMin = new Vector2(-275f, 6f);
			TMP_InputField component2 = ((Component)val).GetComponent<TMP_InputField>();
			((UnityEventBase)(object)component2.onValueChanged).ActuallyRemoveAllListeners();
			((UnityEventBase)(object)component2.onSubmit).ActuallyRemoveAllListeners();
			((UnityEventBase)(object)component2.onEndEdit).ActuallyRemoveAllListeners();
			Button component3 = ((Component)_textboxCopy.Find("btnReset")).GetComponent<Button>();
			((UnityEventBase)(object)component3.onClick).ActuallyRemoveAllListeners();
			Image[] componentsInChildren = ((Component)_textboxCopy).GetComponentsInChildren<Image>();
			foreach (Image val2 in componentsInChildren)
			{
				((Graphic)val2).raycastTarget = true;
			}
			BaseGuiEntry.RemoveLocalisation(((Component)_textboxCopy).gameObject);
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
			if ((Object)(object)_textboxCopy == (Object)null)
			{
				MakeCopy();
			}
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform subCategoryList)
		{
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_006b: Unknown result type (might be due to invalid IL or missing references)
			//IL_0087: Unknown result type (might be due to invalid IL or missing references)
			//IL_008c: Unknown result type (might be due to invalid IL or missing references)
			//IL_008e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0091: Invalid comparison between Unknown and I4
			//IL_0093: Unknown result type (might be due to invalid IL or missing references)
			//IL_0096: Invalid comparison between Unknown and I4
			//IL_0118: Unknown result type (might be due to invalid IL or missing references)
			//IL_0122: Expected O, but got Unknown
			Transform val = Object.Instantiate<Transform>(TextboxCopy, subCategoryList, false);
			((Object)val).name = "sldTextbox";
			TextMeshProUGUI component = ((Component)val.Find("textShape")).GetComponent<TextMeshProUGUI>();
			((TMP_Text)component).text = _settingName;
			((Graphic)component).color = base.TextColor;
			TMP_InputField inputField = ((Component)val.Find("InputField")).GetComponent<TMP_InputField>();
			inputField.contentType = (ContentType)ContentType;
			inputField.characterLimit = CharacterLimit;
			ContentType contentType = ContentType;
			if ((int)contentType != 1)
			{
				if ((int)contentType == 7)
				{
					inputField.inputType = (InputType)2;
				}
				else
				{
					inputField.inputType = (InputType)0;
				}
			}
			else
			{
				inputField.inputType = (InputType)1;
			}
			((UnityEvent<string>)(object)inputField.onEndEdit).AddListener((UnityAction<string>)base.SetValue);
			if (MakerAPI.InsideMaker)
			{
				Singleton<CustomBase>.Instance.lstTmpInputField.Add(inputField);
			}
			Button component2 = ((Component)val.Find("btnReset")).GetComponent<Button>();
			((UnityEvent)component2.onClick).AddListener((UnityAction)delegate
			{
				SetValue(DefaultValue);
			});
			ObservableExtensions.Subscribe<string>(base.BufferedValueChanged, (Action<string>)delegate(string text)
			{
				inputField.text = text;
			});
			LayoutElement component3 = ((Component)val).GetComponent<LayoutElement>();
			component3.flexibleWidth = 1f;
			return ((Component)val).gameObject;
		}
	}
	/// <summary>
	/// Custom control that displays a toggle
	/// </summary>
	public class MakerToggle : BaseEditableGuiEntry<bool>
	{
		private static Transform _toggleCopy;

		/// <summary>
		/// Text shown next to the checkbox
		/// </summary>
		public string DisplayName { get; }

		private static Transform ToggleCopy
		{
			get
			{
				if ((Object)(object)_toggleCopy == (Object)null)
				{
					MakeCopy();
				}
				return _toggleCopy;
			}
		}

		/// <summary>
		/// Create a new custom control. Create and register it in <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" />.
		/// </summary>
		/// <param name="displayName">Text shown next to the checkbox</param>
		/// <param name="category">Category the control will be created under</param>
		/// <param name="owner">Plugin that owns the control</param>
		public MakerToggle(MakerCategory category, string displayName, BaseUnityPlugin owner)
			: this(category, displayName, initialValue: false, owner)
		{
		}

		/// <summary>
		/// Create a new custom control. Create and register it in <see cref="E:KKAPI.Maker.MakerAPI.RegisterCustomSubCategories" />.
		/// </summary>
		/// <param name="displayName">Text shown next to the checkbox</param>
		/// <param name="category">Category the control will be created under</param>
		/// <param name="initialValue">Initial value of the toggle</param>
		/// <param name="owner">Plugin that owns the control</param>
		public MakerToggle(MakerCategory category, string displayName, bool initialValue, BaseUnityPlugin owner)
			: base(category, initialValue, owner)
		{
			DisplayName = displayName;
		}

		private static void MakeCopy()
		{
			//IL_006e: Unknown result type (might be due to invalid IL or missing references)
			Transform existingControl = BaseGuiEntry.GetExistingControl("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsMenuTree/00_FaceTop/tglMouth", "tglCanine");
			Transform val = Object.Instantiate<Transform>(existingControl, BaseGuiEntry.GuiCacheTransfrom, false);
			((Component)val).gameObject.SetActive(false);
			((Object)val).name = "tglSingle";
			Toggle componentInChildren = ((Component)val).GetComponentInChildren<Toggle>();
			((UnityEventBase)componentInChildren.onValueChanged).RemoveAllListeners();
			((Graphic)((Selectable)componentInChildren).image).raycastTarget = true;
			componentInChildren.graphic.raycastTarget = true;
			((Component)componentInChildren).GetComponent<RectTransform>().offsetMax = new Vector2(460f, -8f);
			_toggleCopy = val;
			BaseGuiEntry.RemoveLocalisation(((Component)_toggleCopy).gameObject);
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
			if ((Object)(object)_toggleCopy == (Object)null)
			{
				MakeCopy();
			}
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform subCategoryList)
		{
			//IL_0068: Unknown result type (might be due to invalid IL or missing references)
			Transform val = Object.Instantiate<Transform>(ToggleCopy, subCategoryList, false);
			Toggle tgl = ((Component)val).GetComponentInChildren<Toggle>();
			((UnityEvent<bool>)(object)tgl.onValueChanged).AddListener((UnityAction<bool>)base.SetValue);
			ObservableExtensions.Subscribe<bool>(base.BufferedValueChanged, (Action<bool>)delegate(bool b)
			{
				tgl.isOn = b;
			});
			TextMeshProUGUI componentInChildren = ((Component)val).GetComponentInChildren<TextMeshProUGUI>();
			((TMP_Text)componentInChildren).text = DisplayName;
			((Graphic)componentInChildren).color = base.TextColor;
			LayoutElement component = ((Component)val).GetComponent<LayoutElement>();
			component.flexibleWidth = 1f;
			return ((Component)val).gameObject;
		}
	}
	internal static class SubCategoryCreator
	{
		private static Transform _subCategoryCopy;

		private static Transform _scrollbarCopy;

		private static Transform SubCategoryCopy
		{
			get
			{
				//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
				//IL_00fa: Expected O, but got Unknown
				//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
				//IL_01ab: Expected O, but got Unknown
				if ((Object)(object)_subCategoryCopy == (Object)null)
				{
					Transform val = GameObject.Find("00_FaceTop").transform.Find("tglEar");
					_subCategoryCopy = Object.Instantiate<Transform>(val, BaseGuiEntry.GuiCacheTransfrom, true);
					((Object)_subCategoryCopy).name = "CustomSubcategory" + BaseGuiEntry.GuiApiNameAppendix;
					((Component)_subCategoryCopy).gameObject.SetActive(false);
					BaseGuiEntry.RemoveLocalisation(((Component)_subCategoryCopy).gameObject);
					Toggle component = ((Component)_subCategoryCopy).GetComponent<Toggle>();
					((UnityEventBase)component.onValueChanged).RemoveAllListeners();
					component.isOn = false;
					Transform val2 = _subCategoryCopy.Find("EarTop");
					((Object)val2).name = "CustomSubcategoryTop";
					Object.DestroyImmediate((Object)(object)((Component)val2).GetComponent<CvsEar>());
					Object.DestroyImmediate((Object)(object)((Component)val2).GetComponent<Image>());
					Object.DestroyImmediate((Object)(object)((Component)val2).GetComponent<ContentSizeFitter>());
					Object.DestroyImmediate((Object)(object)((Component)val2).GetComponent<VerticalLayoutGroup>());
					Object.DestroyImmediate((Object)(object)((Component)val2).GetComponent<CanvasRenderer>());
					foreach (Transform item in val2)
					{
						Transform val3 = item;
						Object.Destroy((Object)(object)((Component)val3).gameObject);
					}
					Image[] componentsInChildren = ((Component)_subCategoryCopy).GetComponentsInChildren<Image>();
					foreach (Image val4 in componentsInChildren)
					{
						((Graphic)val4).raycastTarget = true;
					}
					GameObject val5 = GameObject.Find("CustomScene/CustomRoot/FrontUIGroup/CustomUIGroup/CvsMenuTree/03_ClothesTop/tglSocks/SocksTop/Scroll View");
					_scrollbarCopy = Object.Instantiate<Transform>(val5.transform, BaseGuiEntry.GuiCacheTransfrom, true);
					((Component)_scrollbarCopy).gameObject.SetActive(false);
					foreach (Transform item2 in _scrollbarCopy.Find("Viewport/Content"))
					{
						Transform val6 = item2;
						Object.Destroy((Object)(object)((Component)val6).gameObject);
					}
					UI_RaycastCtrl[] componentsInChildren2 = ((Component)_subCategoryCopy).GetComponentsInChildren<UI_RaycastCtrl>(true);
					foreach (UI_RaycastCtrl val7 in componentsInChildren2)
					{
						val7.canvasGrp = null;
						val7.imgRaycastTargetOn = null;
					}
				}
				return _subCategoryCopy;
			}
		}

		private static string GetSubcategoryDisplayName(MakerCategory subCategory)
		{
			if (subCategory.DisplayName != null)
			{
				return subCategory.DisplayName;
			}
			if (!subCategory.SubCategoryName.StartsWith("tgl"))
			{
				return subCategory.SubCategoryName;
			}
			return subCategory.SubCategoryName.Substring(3);
		}

		public static Transform AddNewSubCategory(UI_ToggleGroupCtrl mainCategory, MakerCategory subCategory)
		{
			//IL_008a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0091: Expected O, but got Unknown
			//IL_0118: Unknown result type (might be due to invalid IL or missing references)
			//IL_011d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0124: Unknown result type (might be due to invalid IL or missing references)
			//IL_0130: Expected O, but got Unknown
			KoikatuAPI.Logger.LogDebug((object)("Adding custom subcategory " + subCategory.SubCategoryName + " to " + ((Object)((Component)mainCategory).transform).name));
			Transform transform = Object.Instantiate<GameObject>(((Component)SubCategoryCopy).gameObject, ((Component)mainCategory).transform, true).transform;
			((Object)transform).name = subCategory.SubCategoryName;
			Transform val = transform.Find("CustomSubcategoryTop");
			((Object)val).name = subCategory.SubCategoryName + "Top";
			foreach (Transform item in ((Component)val).transform)
			{
				Transform val2 = item;
				Object.Destroy((Object)(object)((Component)val2).gameObject);
			}
			((TMP_Text)((Component)transform).GetComponentInChildren<TextMeshProUGUI>()).text = GetSubcategoryDisplayName(subCategory);
			Toggle component = ((Component)transform).GetComponent<Toggle>();
			component.group = ((Component)((Component)mainCategory).transform).GetComponent<ToggleGroup>();
			CanvasGroup component2 = ((Component)val).GetComponent<CanvasGroup>();
			mainCategory.items = CollectionExtensions.AddItem<ItemInfo>(mainCategory.items.Where((ItemInfo x) => (Object)(object)x.tglItem != (Object)null), new ItemInfo
			{
				tglItem = component,
				cgItem = component2
			}).ToArray();
			((MonoBehaviour)KoikatuAPI.Instance).StartCoroutine(FinishInit(val));
			((Component)transform).gameObject.SetActive(true);
			return transform;
		}

		private static IEnumerator FinishInit(Transform trTop)
		{
			yield return null;
			Transform val = Object.Instantiate<Transform>(_scrollbarCopy, trTop, true);
			((Object)val).name = "Scroll View";
			RectTransform component = ((Component)val).GetComponent<RectTransform>();
			component.offsetMax = new Vector2(472f, 0f);
			component.offsetMin = new Vector2(0f, -952f);
			((Graphic)((Component)val.Find("Viewport/Content")).GetComponent<Image>()).raycastTarget = true;
			((Graphic)((Component)val.Find("Scrollbar Vertical")).GetComponent<Image>()).raycastTarget = true;
			((Component)val).gameObject.SetActive(true);
			yield return (object)new WaitUntil((Func<bool>)(() => MakerAPI.InsideAndLoaded));
			UI_RaycastCtrl componentInChildren = ((Component)trTop).GetComponentInChildren<UI_RaycastCtrl>(true);
			if (componentInChildren != null)
			{
				componentInChildren.Reset();
			}
			GameObjectExtensions.SetActiveIfDifferent(((Component)trTop).gameObject, true);
		}
	}
}
namespace KKAPI.Maker.UI.Sidebar
{
	/// <summary>
	/// Marks the control as being intended for use on Control Panel sidebar in chara maker
	/// </summary>
	public interface ISidebarControl
	{
	}
	/// <summary>
	/// A separator to be used in the right "Control Panel" sidebar in character maker.
	/// The space is limited so use sparingly.
	/// </summary>
	public class SidebarSeparator : BaseGuiEntry, ISidebarControl
	{
		/// <inheritdoc />
		public SidebarSeparator(BaseUnityPlugin owner)
			: base(null, owner)
		{
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform subCategoryList)
		{
			Transform existingControl = BaseGuiEntry.GetExistingControl("CustomScene/CustomRoot/FrontUIGroup/CvsDraw/Top", "Separate");
			return Object.Instantiate<GameObject>(((Component)existingControl).gameObject, ((Component)existingControl).transform.parent);
		}
	}
	/// <summary>
	/// A toggle to be used in the right "Control Panel" sidebar in character maker.
	/// The space is limited so use sparingly.
	/// </summary>
	public class SidebarToggle : BaseEditableGuiEntry<bool>, ISidebarControl
	{
		/// <summary>
		/// Text displayed next to the checkbox
		/// </summary>
		public string Text { get; }

		/// <inheritdoc />
		public SidebarToggle(string text, bool initialValue, BaseUnityPlugin owner)
			: base((MakerCategory)null, initialValue, owner)
		{
			Text = text;
		}

		/// <inheritdoc />
		protected internal override void Initialize()
		{
		}

		/// <inheritdoc />
		protected override GameObject OnCreateControl(Transform subCategoryList)
		{
			//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
			Transform existingControl = BaseGuiEntry.GetExistingControl("CustomScene/CustomRoot/FrontUIGroup/CvsDraw/Top", "tglBlink");
			GameObject val = Object.Instantiate<GameObject>(((Component)existingControl).gameObject, ((Component)existingControl).transform.parent);
			BaseGuiEntry.RemoveLocalisation(val);
			Toggle tgl = val.GetComponentInChildren<Toggle>();
			tgl.graphic.raycastTarget = true;
			((UnityEventBase)tgl.onValueChanged).RemoveAllListeners();
			((UnityEvent<bool>)(object)tgl.onValueChanged).AddListener((UnityAction<bool>)base.SetValue);
			ObservableExtensions.Subscribe<bool>(base.BufferedValueChanged, (Action<bool>)delegate(bool isOn)
			{
				tgl.isOn = isOn;
			});
			TextMeshProUGUI componentInChildren = val.GetComponentInChildren<TextMeshProUGUI>();
			((TMP_Text)componentInChildren).text = Text;
			((Graphic)componentInChildren).color = base.TextColor;
			((Component)componentInChildren).GetComponent<RectTransform>().SetSizeWithCurrentAnchors((Axis)0, 145f);
			return val;
		}
	}
}
namespace KKAPI.MainGame
{
	internal static class CustomActionIcon
	{
		private sealed class ActionIconEntry
		{
			public readonly Texture Icon;

			public readonly Color Color;

			public readonly string PopupText;

			public readonly int MapNo;

			public readonly Vector3 Position;

			public readonly Action OnOpen;

			public readonly Action<TriggerEnterExitEvent> OnCreated;

			public Object Instance;

			public ActionIconEntry(int mapNo, Vector3 position, Texture icon, Color color, string popupText, Action onOpen, Action<TriggerEnterExitEvent> onCreated)
			{
				//IL_001e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0020: Unknown result type (might be due to invalid IL or missing references)
				//IL_0035: Unknown result type (might be due to invalid IL or missing references)
				//IL_0036: Unknown result type (might be due to invalid IL or missing references)
				OnOpen = onOpen;
				OnCreated = onCreated;
				Icon = icon;
				Color = color;
				PopupText = popupText;
				MapNo = mapNo;
				Position = position;
			}

			public void Dispose()
			{
				Object.Destroy(Instance);
			}
		}

		private static readonly List<ActionIconEntry> _entries = new List<ActionIconEntry>();

		public static IDisposable AddActionIcon(int mapNo, Vector3 position, Texture icon, Color color, string popupText, Action onOpen, Action<TriggerEnterExitEvent> onCreated = null, bool delayed = true, bool immediate = false)
		{
			//IL_0040: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)icon == (Object)null)
			{
				throw new ArgumentNullException("icon");
			}
			if (popupText == null)
			{
				throw new ArgumentNullException("popupText");
			}
			if (onOpen == null)
			{
				throw new ArgumentNullException("onOpen");
			}
			Object.DontDestroyOnLoad((Object)(object)icon);
			ActionIconEntry entry = new ActionIconEntry(mapNo, position, icon, color, popupText, onOpen, onCreated);
			if (delayed)
			{
				_entries.Add(entry);
			}
			if (immediate && SingletonInitializer<ActionScene>.initialized)
			{
				Player player = SingletonInitializer<ActionScene>.instance.Player;
				if (player != null && ((Base)player).mapNo == mapNo)
				{
					SpawnActionPoint(entry, 100);
				}
			}
			return Disposable.Create((Action)delegate
			{
				_entries.Remove(entry);
				entry.Dispose();
			});
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(ActionMap), "Reserve")]
		private static void OnMapChangedHook(ActionMap __instance)
		{
			//IL_006e: Unknown result type (might be due to invalid IL or missing references)
			if ((Object)(object)((BaseMap)__instance).mapRoot == (Object)null || ((BaseMap)__instance).isMapLoading)
			{
				return;
			}
			int num = 0;
			foreach (ActionIconEntry entry in _entries)
			{
				if (entry.MapNo == ((BaseMap)__instance).no && entry.Instance == (Object)null)
				{
					try
					{
						SpawnActionPoint(entry, num);
						num++;
					}
					catch (Exception arg)
					{
						KoikatuAPI.Logger.LogError((object)$"Failed to created custom action point on map no {((BaseMap)__instance).no} at {entry.Position}\n{arg}");
					}
				}
			}
			if (num > 0)
			{
				KoikatuAPI.Logger.LogDebug((object)$"Created {num} custom action points on map no {((BaseMap)__instance).no}");
			}
		}

		private static void SpawnActionPoint(ActionIconEntry iconEntry, int created)
		{
			//IL_011f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0126: Expected O, but got Unknown
			//IL_0170: Unknown result type (might be due to invalid IL or missing references)
			//IL_0180: Unknown result type (might be due to invalid IL or missing references)
			//IL_0185: Unknown result type (might be due to invalid IL or missing references)
			//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
			//IL_01cd: Unknown result type (might be due to invalid IL or missing references)
			GameObject val = CommonLib.LoadAsset<GameObject>("map/playeractionpoint/00.unity3d", "PlayerActionPoint_05", true, "", true);
			((Object)val.gameObject).name = "CustomActionPoint_" + created;
			GameObject val2 = GameObject.Find("Map/ActionPoints");
			val.transform.SetParent(val2.transform, true);
			PlayerActionPoint componentInChildren = val.GetComponentInChildren<PlayerActionPoint>();
			GameObject gameObject = ((Component)componentInChildren).gameObject;
			((Object)((Component)componentInChildren).gameObject).name = ((Object)val).name;
			Transform transform = ((Component)componentInChildren).transform;
			Renderer val3 = componentInChildren.renderers.Reverse().First(delegate(Renderer x)
			{
				Texture mainTexture = x.material.mainTexture;
				return mainTexture.width == 256 && mainTexture.height == 256;
			});
			Animator animator = componentInChildren.animator;
			Renderer[] renderers = componentInChildren.renderers;
			ParticleSystem[] particles = componentInChildren.particleSystems;
			KoikatuAPI.Assert(particles.Length == 3, "SpawnActionPoint particles.Length == 3 failed");
			((Component)componentInChildren).gameObject.layer = LayerMask.NameToLayer("Action/ActionPoint");
			foreach (Transform item in ((Component)componentInChildren).transform.parent)
			{
				Transform val4 = item;
				if ((Object)(object)val4 != (Object)(object)((Component)componentInChildren).transform)
				{
					Object.Destroy((Object)(object)((Component)val4).gameObject);
				}
			}
			Object.DestroyImmediate((Object)(object)componentInChildren, false);
			transform.position = iconEntry.Position;
			Color color = iconEntry.Color;
			Renderer[] array = renderers;
			foreach (Renderer val5 in array)
			{
				val5.material.color = color;
			}
			ParticleSystem[] array2 = particles;
			foreach (ParticleSystem val6 in array2)
			{
				val6.startColor = color;
			}
			particles[0].Play();
			particles[1].Stop();
			particles[2].Stop();
			TriggerEnterExitEvent evt = gameObject.AddComponent<TriggerEnterExitEvent>();
			val3.material.mainTexture = iconEntry.Icon;
			bool playerInRange = false;
			evt.onTriggerEnter += delegate(Collider c)
			{
				if (((Component)c).CompareTag("Player"))
				{
					playerInRange = true;
					animator.Play(Animation.SpinState);
					Sound.Play((Type)3, Sound.SEClipTable[56], 0f);
					((Component)c).GetComponent<Player>().actionPointList.Add((Component)(object)evt);
					SingletonInitializer<ActionScene>.instance.actionChangeUI.Set((ActionType)7);
					((TMP_Text)SingletonInitializer<ActionScene>.instance.actionChangeUI._text).text = iconEntry.PopupText;
					particles[0].Stop();
					particles[1].Play();
					particles[2].Play();
				}
			};
			evt.onTriggerExit += delegate(Collider c)
			{
				if (((Component)c).CompareTag("Player"))
				{
					playerInRange = false;
					animator.Play(Animation.IdleState);
					((Component)c).GetComponent<Player>().actionPointList.Remove((Component)(object)evt);
					SingletonInitializer<ActionScene>.instance.actionChangeUI.Remove((ActionType)7);
					particles[0].Play();
					particles[1].Stop();
					particles[2].Stop();
				}
			};
			DisposableExtensions.AddTo<IDisposable>(ObservableExtensions.Subscribe<Unit>(ObservableTriggerExtensions.UpdateAsObservable((Component)(object)evt), (Action<Unit>)delegate
			{
				//IL_001b: Unknown result type (might be due to invalid IL or missing references)
				bool flag = !Game.IsRegulate(true) && SingletonInitializer<ActionScene>.initialized;
				if (flag)
				{
					ActionScene instance = SingletonInitializer<ActionScene>.instance;
					flag = (int)instance.regulate == 0 && ((Object)(object)instance.AdvScene == (Object)null || !((Component)instance.AdvScene).gameObject.activeSelf) && !TalkScene.isPaly;
				}
				if (renderers[0].enabled != flag)
				{
					Renderer[] array3 = renderers;
					foreach (Renderer val7 in array3)
					{
						val7.enabled = flag;
					}
					if (!flag)
					{
						particles[0].Stop();
						particles[1].Stop();
						particles[2].Stop();
					}
					else
					{
						particles[0].Play();
						particles[1].Stop();
						particles[2].Stop();
					}
				}
				if (flag && playerInRange && ActionInput.isAction && !SingletonInitializer<ActionScene>.instance.Player.isActionNow)
				{
					iconEntry.OnOpen();
				}
			}), (Component)(object)evt);
			iconEntry.Instance = (Object)(object)val;
			iconEntry.OnCreated?.Invoke(evt);
		}
	}
	/// <summary>
	/// Used to add custom buttons to the H Scene "trespassing" menu (red button below position selections on the right, originally used when having H near another girl so you can start 3P).
	/// Warning: Works both in main game and FreeH by default! If you don't want your button to appear in FreeH then check for <code>!hSprite.flags.isFreeH</code> in your spawnConditionCheck.
	/// </summary>
	public static class CustomTrespassingHsceneButtons
	{
		private static class Hooks
		{
			private static bool? _defaultBtnShown;

			private static bool _applied;

			public static void ApplyHooks()
			{
				if (!_applied)
				{
					Harmony.CreateAndPatchAll(typeof(Hooks), typeof(Hooks).FullName);
					_applied = true;
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(HSprite), "InitTrespassingHelp")]
			private static void InitTrespassingHelpPost(HSprite __instance)
			{
				bool activeSelf = ((Component)__instance.btnTrespassing).gameObject.activeSelf;
				int num = SpawnButtons(__instance, activeSelf ? 1 : 0);
				if (num > 0)
				{
					GameObjectExtensions.SetActiveIfDifferent(((Component)__instance.btnTrespassing).gameObject, true);
					_defaultBtnShown = activeSelf;
				}
				else
				{
					_defaultBtnShown = null;
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(HSprite), "InitPointMenuAndHelp")]
			private static void InitPointMenuAndHelpPost(HSprite __instance)
			{
				if (_defaultBtnShown == false)
				{
					__instance.autoDisableTrespassingHelp.ForceFlag();
					GameObjectExtensions.SetActiveIfDifferent(((Component)__instance.autoDisableTrespassingHelp).gameObject, false);
					((HSceneSpriteObjectCategory)__instance.menuActionSub).SetActive(false, 7);
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(HSprite), "OnActionMenu")]
			private static void InitPointMenuAndHelpPost(HSprite __instance, int _kind)
			{
				if (!_defaultBtnShown.HasValue)
				{
					return;
				}
				if (_kind == 3)
				{
					bool flag;
					if (_defaultBtnShown == false)
					{
						((HSceneSpriteObjectCategory)__instance.menuActionSub).SetActive(false, 7);
						flag = !_customTrespassingButtons.Any((CustomTrespassingButton x) => (Object)(object)x.Instance != (Object)null && x.Instance.activeSelf);
					}
					else
					{
						flag = !((Component)__instance.autoDisableTrespassingHelp).gameObject.activeSelf;
					}
					if (flag)
					{
						foreach (CustomTrespassingButton customTrespassingButton in _customTrespassingButtons)
						{
							if ((Object)(object)customTrespassingButton.Instance != (Object)null)
							{
								GameObjectExtensions.SetActiveIfDifferent(customTrespassingButton.Instance, true);
							}
						}
						return;
					}
				}
				foreach (CustomTrespassingButton customTrespassingButton2 in _customTrespassingButtons)
				{
					if ((Object)(object)customTrespassingButton2.Instance != (Object)null)
					{
						GameObjectExtensions.SetActiveIfDifferent(customTrespassingButton2.Instance, false);
					}
				}
			}
		}

		private sealed class CustomTrespassingButton : IDisposable
		{
			public readonly string ButtonText;

			public readonly Action<HSprite> OnButtonClicked;

			public readonly Func<HSprite, bool> SpawnConditionCheck;

			public GameObject Instance;

			public CustomTrespassingButton(string buttonText, Func<HSprite, bool> spawnConditionCheck, Action<HSprite> onButtonClicked)
			{
				ButtonText = buttonText ?? throw new ArgumentNullException("buttonText");
				SpawnConditionCheck = spawnConditionCheck;
				OnButtonClicked = onButtonClicked ?? throw new ArgumentNullException("onButtonClicked");
			}

			public void Dispose()
			{
				if ((Object)(object)Instance != (Object)null)
				{
					HSprite val = Object.FindObjectOfType<HSprite>();
					if ((Object)(object)val != (Object)null)
					{
						((HSceneSpriteObjectCategory)val.menuActionSub).lstObj.Remove(Instance);
						val.menuActionSub.makeParent.Remove(Instance);
					}
					Object.Destroy((Object)(object)Instance);
				}
				Instance = null;
			}
		}

		private static readonly List<CustomTrespassingButton> _customTrespassingButtons = new List<CustomTrespassingButton>();

		public static IDisposable AddHsceneTrespassingButtonWithConfirmation(string buttonText, Func<HSprite, bool> spawnConditionCheck, string confirmBoxTitle, string confirmBoxSentence, Action<HSprite> onConfirmed)
		{
			return AddHsceneTrespassingButton(buttonText, spawnConditionCheck, delegate(HSprite hSprite)
			{
				Status status = ConfirmDialog.status;
				status.Title = confirmBoxTitle;
				status.Sentence = confirmBoxSentence;
				status.Yes = delegate
				{
					onConfirmed(hSprite);
				};
				status.No = delegate
				{
				};
				ConfirmDialog.Load();
			});
		}

		public static IDisposable AddHsceneTrespassingButton(string buttonText, Func<HSprite, bool> spawnConditionCheck, Action<HSprite> onButtonClicked)
		{
			CustomTrespassingButton btn = new CustomTrespassingButton(buttonText, spawnConditionCheck, onButtonClicked);
			_customTrespassingButtons.Add(btn);
			Hooks.ApplyHooks();
			return Disposable.Create((Action)delegate
			{
				btn.Dispose();
				_customTrespassingButtons.Remove(btn);
			});
		}

		private static int SpawnButtons(HSprite hSprite, int existingButtons)
		{
			int num = 0;
			foreach (CustomTrespassingButton customTrespassingButton in _customTrespassingButtons)
			{
				try
				{
					customTrespassingButton.Dispose();
					if (SpawnSingleButton(num + existingButtons, hSprite, customTrespassingButton))
					{
						num++;
					}
				}
				catch (Exception arg)
				{
					KoikatuAPI.Logger.LogWarning((object)$"Failed to spawn CustomTrespassingButton text={customTrespassingButton.ButtonText.Replace('\r', ' ').Replace('\n', ' ')}\n{arg}");
				}
			}
			if (num > 0)
			{
				KoikatuAPI.Logger.LogInfo((object)$"Created {num} CustomTrespassingButtons ({existingButtons} already existed)");
			}
			return num;
		}

		private static bool SpawnSingleButton(int id, HSprite hSprite, CustomTrespassingButton buttonData)
		{
			//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b0: Expected O, but got Unknown
			//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
			//IL_0132: Unknown result type (might be due to invalid IL or missing references)
			//IL_013c: Expected O, but got Unknown
			if (buttonData.SpawnConditionCheck != null && !buttonData.SpawnConditionCheck(hSprite))
			{
				return false;
			}
			GameObject val = ((HSceneSpriteObjectCategory)hSprite.menuActionSub).GetObject(7);
			GameObject val2 = Object.Instantiate<GameObject>(val, val.transform.parent, false);
			try
			{
				((Object)val2).name = "CustomTrespassButton_" + id;
				Object.DestroyImmediate((Object)(object)val2.GetComponent<TextChangeCtrl>());
				Object.DestroyImmediate((Object)(object)val2.GetComponent<HSpriteAutoDisable>());
				PointerAction component = val2.GetComponent<PointerAction>();
				component.listDownAction.Add(new UnityAction(hSprite.OnMouseDownSlider));
				((TMP_Text)val2.GetComponentInChildren<TextMeshProUGUI>()).text = buttonData.ButtonText;
				TransformPositionEx.SetLocalPositionY(val2.transform, val2.transform.localPosition.y - (float)(100 * id));
				Button component2 = val2.GetComponent<Button>();
				ButtonClickedEvent onClick = component2.onClick;
				((UnityEventBase)onClick).m_Calls.Clear();
				((UnityEventBase)onClick).m_Calls.ClearPersistent();
				((UnityEventBase)onClick).m_PersistentCalls.Clear();
				((UnityEventBase)onClick).m_CallsDirty = false;
				((UnityEvent)component2.onClick).AddListener((UnityAction)delegate
				{
					if (!Scene.IsNowLoadingFade && !(Scene.NowSceneNames[0] != "HProc") && hSprite.IsSpriteAciotn())
					{
						Sound.Play((SystemSE)9);
						buttonData.OnButtonClicked(hSprite);
					}
				});
				((HSceneSpriteObjectCategory)hSprite.menuActionSub).lstObj.Add(val2);
				hSprite.menuActionSub.makeParent.Add(val2);
				buttonData.Instance = val2;
			}
			catch
			{
				Object.Destroy((Object)(object)val2);
				throw;
			}
			return true;
		}
	}
	/// <summary>
	/// Allows adding custom topics to the game. You can use them when talking to characters to trigger your own custom events or other actions.
	/// Topics should be registered while still in the title menu or earlier (before the player loads a save file or starts a new game), but registering them later can work too (make sure to test well).
	/// Only useful in the story mode.
	/// </summary>
	public static class TopicApi
	{
		/// <summary>
		/// Apply results of talking about a custom topic. Fired immediately after the ADV scene ends.
		/// Return value is used to add to basic parameters with a fancy animation. The topic field takes an index of the <see cref="P:Manager.GameAssist.topicDrops" /> list (it has an ID of a topic and a % chance of it dropping, it's better to just do it on your own instead of trying to use this).
		/// </summary>
		/// <param name="scene">Talk scene we are in</param>
		/// <param name="topicNo">ID of the custom topic we are talking about</param>
		/// <param name="personality">Personality of the heroine</param>
		/// <param name="isNpc">Is the heroine an NPC (namely the island girl)</param>
		/// <param name="advVars">Variable dictionary from the ADV scene.
		/// You can use this to show choices in your custom ADV scene for player to click (with the Choice command), then set a variable based on what the player chooses (with the VAR command), and finally look for your variable in this dictionary and decide what to do.
		/// In case you want to give the player a cancel option, you can work around the topic being removed at the end by using <see cref="M:KKAPI.MainGame.TopicApi.AddTopicToInventory(System.Int32,System.Boolean,System.Int32)" /> with popup disabled to give it back.</param>
		public delegate ChangeValueTopicInfo GetTopicADVresult(TalkScene scene, int topicNo, int personality, bool isNpc, Dictionary<string, ValData> advVars);

		/// <summary>
		/// Apply results of talking about a custom topic. Fired immediately after the ADV scene ends.
		/// Return value is used to add to basic parameters with a fancy animation.
		/// </summary>
		/// <param name="scene">Talk scene we are in</param>
		/// <param name="topicNo">ID of the custom topic we are talking about</param>
		/// <param name="personality">Personality of the heroine</param>
		/// <param name="isNpc">Is the heroine an NPC (namely the island girl)</param>
		public delegate List<Transfer> GetTopicADVscript(TalkScene scene, int topicNo, int personality, bool isNpc);

		/// <summary>
		/// Category of your topic. Changes which icon is shown, how it can be obtained and when it is shown.
		/// </summary>
		public enum TopicCategory
		{
			/// <summary>
			/// Used for topics related to playing and lazing around.
			/// Can be traded for in the topic exchange shop.
			/// ??? Can randomly drop if the rarity is <see cref="F:KKAPI.MainGame.TopicApi.TopicRarity.Rarity3" /> or lower. (is it a predefined drop table?)
			/// Shown with an icon of beach sunbed and umbrella.
			/// </summary>
			Leisure,
			/// <summary>
			/// Used for topics related to nature.
			/// Can be traded for in the topic exchange shop.
			/// ??? Can randomly drop if the rarity is <see cref="F:KKAPI.MainGame.TopicApi.TopicRarity.Rarity3" /> or lower. (is it a predefined drop table?)
			/// Shown with an icon of a flower.
			/// </summary>
			Nature,
			/// <summary>
			/// Used for topics related to the sea and sea creatures.
			/// Can be traded for in the topic exchange shop.
			/// ??? Can randomly drop if the rarity is <see cref="F:KKAPI.MainGame.TopicApi.TopicRarity.Rarity3" /> or lower. (is it a predefined drop table?)
			/// Shown with an icon of a shell.
			/// </summary>
			Sealife,
			/// <summary>
			/// Used for topics related to the occult and traditions.
			/// Can be traded for in the topic exchange shop.
			/// ??? Can randomly drop if the rarity is <see cref="F:KKAPI.MainGame.TopicApi.TopicRarity.Rarity3" /> or lower. (is it a predefined drop table?)
			/// Shown with an icon of a weird painted face.
			/// </summary>
			Occult,
			/// <summary>
			/// Used for topics related to love and eros.
			/// Topics with this category will not appear when talking with NPCs (island girl), with virgins, or if the R18 patch is not installed.
			/// ??? Can randomly drop if the rarity is <see cref="F:KKAPI.MainGame.TopicApi.TopicRarity.Rarity3" /> or lower. (is it a predefined drop table?)
			/// Can NOT be traded for in the topic exchange shop.
			/// If the rarity is <see cref="F:KKAPI.MainGame.TopicApi.TopicRarity.Rarity3" /> or <see cref="F:KKAPI.MainGame.TopicApi.TopicRarity.Rarity4" />, it can be randomly bought in night shop with the "Ask for a random topic" item.
			/// Shown with an icon of hearts.
			/// </summary>
			Love
		}

		/// <summary>
		/// Rarity of the topic. Changes what color background is used and how it can be obtained.
		/// </summary>
		public enum TopicRarity
		{
			/// <summary>
			/// Can drop on the map.
			/// </summary>
			Rarity1,
			/// <summary>
			/// Can drop on the map.
			/// </summary>
			Rarity2,
			/// <summary>
			/// Can only drop if player has the "good topic drops" prayer effect.
			/// </summary>
			Rarity3,
			/// <summary>
			/// Can't drop. It needs to be added through code or obtained through the topic merge shop.
			/// </summary>
			Rarity4,
			/// <summary>
			/// Can't drop. It needs to be added through code or obtained through the topic merge shop.
			/// </summary>
			Rarity5
		}

		private sealed class CustomTopicInfo
		{
			public readonly Param Param;

			public readonly GetTopicADVresult ResultGetter;

			public readonly GetTopicADVscript ScriptGetter;

			public CustomTopicInfo(Param param, GetTopicADVscript scriptGetter, GetTopicADVresult resultGetter)
			{
				Param = param;
				ScriptGetter = scriptGetter;
				ResultGetter = resultGetter;
			}
		}

		private static class TopicHooks
		{
			private static bool _topichooked;

			public static void ApplyHooksIfNeeded()
			{
				//IL_0022: Unknown result type (might be due to invalid IL or missing references)
				//IL_0028: Expected O, but got Unknown
				//IL_004e: Unknown result type (might be due to invalid IL or missing references)
				//IL_005b: Expected O, but got Unknown
				//IL_0085: Unknown result type (might be due to invalid IL or missing references)
				//IL_0091: Expected O, but got Unknown
				if (!_topichooked)
				{
					_topichooked = true;
					KoikatuAPI.Logger.LogWarning((object)"TopicHooks.ApplyHooks");
					Harmony val = new Harmony("TopicApi_Hooks");
					val.Patch((MethodBase)AccessTools.PropertySetter(typeof(ActionScene), "_topicDic"), (HarmonyMethod)null, new HarmonyMethod(typeof(TopicHooks), "TopicDicSetHook", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
					val.PatchMoveNext(AccessTools.Method(typeof(TalkScene), "CommandFunc", (Type[])null, (Type[])null), null, null, new HarmonyMethod(typeof(TopicHooks), "TryPlayCustomTopicAdvTpl", (Type[])null));
				}
			}

			public static void TopicDicSetHook(ActionScene __instance)
			{
				foreach (KeyValuePair<int, CustomTopicInfo> customTopic in _customTopics)
				{
					int key = customTopic.Key;
					if (__instance._topicDic.ContainsKey(key))
					{
						KoikatuAPI.Logger.LogWarning((object)$"Overwriting existing topic No={key} Name={__instance._topicDic[key].Name} with Name={customTopic.Value.Param.Name}");
					}
					__instance._topicDic[key] = customTopic.Value.Param;
				}
			}

			private static IEnumerable<CodeInstruction> TryPlayCustomTopicAdvTpl(IEnumerable<CodeInstruction> instructions)
			{
				//IL_0008: Unknown result type (might be due to invalid IL or missing references)
				//IL_0026: Unknown result type (might be due to invalid IL or missing references)
				//IL_002c: Expected O, but got Unknown
				//IL_0059: Unknown result type (might be due to invalid IL or missing references)
				//IL_005f: Expected O, but got Unknown
				//IL_0083: Unknown result type (might be due to invalid IL or missing references)
				//IL_0089: Expected O, but got Unknown
				//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
				//IL_00c5: Expected O, but got Unknown
				//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
				//IL_00ef: Expected O, but got Unknown
				//IL_0124: Unknown result type (might be due to invalid IL or missing references)
				//IL_012a: Expected O, but got Unknown
				//IL_014b: Unknown result type (might be due to invalid IL or missing references)
				//IL_0152: Expected O, but got Unknown
				//IL_017c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0182: Expected O, but got Unknown
				//IL_018a: Unknown result type (might be due to invalid IL or missing references)
				//IL_0190: Expected O, but got Unknown
				CodeMatcher val = new CodeMatcher(instructions, (ILGenerator)null).MatchForward(true, (CodeMatch[])(object)new CodeMatch[1]
				{
					new CodeMatch((OpCode?)OpCodes.Ldstr, (object)"話題を振る", (string)null)
				}).MatchForward(true, (CodeMatch[])(object)new CodeMatch[1]
				{
					new CodeMatch((OpCode?)OpCodes.Call, (object)AccessTools.PropertyGetter(typeof(TalkScene), "isNPC"), (string)null)
				}).Advance(1)
					.ThrowIfNotMatch("Brtrue not found", (CodeMatch[])(object)new CodeMatch[1]
					{
						new CodeMatch((OpCode?)OpCodes.Brtrue, (object)null, (string)null)
					});
				int pos = val.Pos;
				Label elseLabel = (Label)val.Operand;
				val.MatchForward(false, (CodeMatch[])(object)new CodeMatch[1]
				{
					new CodeMatch((Func<CodeInstruction, bool>)((CodeInstruction instruction) => instruction.labels.Contains(elseLabel)), (string)null)
				}).Advance(-1).ThrowIfNotMatch("Br not found", (CodeMatch[])(object)new CodeMatch[1]
				{
					new CodeMatch((OpCode?)OpCodes.Br, (object)null, (string)null)
				});
				object operand = val.Operand;
				val.Advance(pos - val.Pos).ThrowIfNotMatch("Brtrue not found 2", (CodeMatch[])(object)new CodeMatch[1]
				{
					new CodeMatch((OpCode?)OpCodes.Brtrue, (object)null, (string)null)
				});
				val.Advance(-2);
				CodeInstruction val2 = new CodeInstruction(val.Opcode, val.Operand);
				val.Advance(1).Insert((CodeInstruction[])(object)new CodeInstruction[3]
				{
					new CodeInstruction(OpCodes.Call, (object)AccessTools.Method(typeof(TopicHooks), "TryPlayCustomTopicAdvHook", (Type[])null, (Type[])null)),
					new CodeInstruction(OpCodes.Brtrue, operand),
					val2
				});
				return val.Instructions();
			}

			private static bool TryPlayCustomTopicAdvHook(TalkScene scene)
			{
				//IL_0083: Unknown result type (might be due to invalid IL or missing references)
				//IL_0088: Unknown result type (might be due to invalid IL or missing references)
				//IL_008c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0091: Unknown result type (might be due to invalid IL or missing references)
				//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
				Param val = scene.topics[scene.selectTopic];
				int no = val.No;
				_customTopics.TryGetValue(no, out var value);
				if (value != null)
				{
					KoikatuAPI.Logger.LogDebug((object)("Handling custom topic No=" + no));
					List<Transfer> list = value.ScriptGetter(scene, no, ((CharaData)scene.targetHeroine).personality, scene.isNPC);
					if (list != null)
					{
						KoikatuAPI.Logger.LogDebug((object)"Playing ADV scene for the topic");
						UniTask val2 = scene.StartADV(list, CancellationToken.None);
						Awaiter awaiter = ((UniTask)(ref val2)).GetAwaiter();
						((Awaiter)(ref awaiter)).GetResult();
						Dictionary<string, ValData> advVars = (SingletonInitializer<ActionScene>.initialized ? SingletonInitializer<ActionScene>.instance.AdvScene.Scenario.Vars : SceneParameter.advScene.Scenario.Vars);
						ChangeValueTopicInfo val3 = value.ResultGetter(scene, no, ((CharaData)scene.targetHeroine).personality, scene.isNPC, advVars);
						scene.m_CVInfo = (ChangeValueAbstractInfo)(((object)val3) ?? ((object)new ChangeValueTopicInfo(0, 0, 0)));
					}
					return true;
				}
				return false;
			}
		}

		private static readonly Dictionary<int, CustomTopicInfo> _customTopics = new Dictionary<int, CustomTopicInfo>();

		/// <summary>
		/// Add a custom topic to the game.
		/// Custom topics can not be asked about by heroines when using the "listen" option, and selecting a custom topic as an answer will always result in failing the prompt. You can only use custom topics when talking to the heroine (speech bubble icon).
		/// If you want your topic to not be obtainable outside of giving it to the player through code, you need to set rarity to <see cref="F:KKAPI.MainGame.TopicApi.TopicRarity.Rarity4" /> or higher (unless the category is <see cref="F:KKAPI.MainGame.TopicApi.TopicCategory.Love" />, then it has to be <see cref="F:KKAPI.MainGame.TopicApi.TopicRarity.Rarity5" />. (??? drop tables would make it safe as long as it's not buyable)
		/// </summary>
		/// <param name="topicNo">Unique ID of the topic.
		/// This ID is used in the save file to keep track of owned and used topics, so it has to always be the same between game starts (i.e. use a hardcoded number and never change it).
		/// Topic IDs below 100 are reserved for the base game. For safety it's best to use IDs above 100000. Be careful to not conflict with other plugins!</param>
		/// <param name="topicName">Name of your topic shown on the lists.</param>
		/// <param name="category">Category of your topic. Changes which icon is shown, how it can be obtained and when it is shown.</param>
		/// <param name="rarity">Rarity of your topic. Changes what color background is used and how it can be obtained.</param>
		/// <param name="getAdvScript">Called when player chooses your topic to talk about. It should return a valid ADV event (remember to add Close at the end!) or null if you don't want to display anything. You can use the ADVEditor plugin to create your own scenes. The base game uses different variations of events based on the personality and sometimes relationship of the character you talk to. You can do the same by checking the personality and isNPC parameters.</param>
		/// <param name="getAdvResult">Called after your ADV event from 'getAdvScript' finishes. You can change basic stats with the return value (they will be animated), or do something else (return null if you don't want to change any basic stats).</param>
		/// <returns>Dispose the return value to remove the topic. Warning: This is intended only for development use! This might not remove the topic immediately or fully, and you might need to go back to title menu and load the game again for the changes to take effect. Disposing won't clear the topic from topic inventory or other similar lists.</returns>
		public static IDisposable RegisterTopic(int topicNo, string topicName, TopicCategory category, TopicRarity rarity, GetTopicADVscript getAdvScript, GetTopicADVresult getAdvResult)
		{
			//IL_0090: Unknown result type (might be due to invalid IL or missing references)
			//IL_0095: Unknown result type (might be due to invalid IL or missing references)
			//IL_009c: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
			//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
			//IL_00c5: Expected O, but got Unknown
			if (StudioAPI.InsideStudio)
			{
				return Disposable.Empty;
			}
			if (topicNo < 100)
			{
				throw new ArgumentOutOfRangeException("topicNo", topicNo, "Topic IDs below 100 are reserved for the base game");
			}
			if (topicName == null)
			{
				throw new ArgumentNullException("topicName");
			}
			if (!Enum.IsDefined(typeof(TopicCategory), category))
			{
				throw new ArgumentOutOfRangeException("category", category, "Invalid TopicCategory");
			}
			if (!Enum.IsDefined(typeof(TopicRarity), rarity))
			{
				throw new ArgumentOutOfRangeException("rarity", rarity, "Invalid TopicRarity");
			}
			return RegisterTopic(new Param
			{
				No = topicNo,
				Name = topicName,
				Category = (int)category,
				Rarity = (int)rarity,
				RarityName = "Modded"
			}, getAdvScript, getAdvResult);
		}

		public static IDisposable RegisterTopic(Param param, GetTopicADVscript getAdvScript, GetTopicADVresult getAdvResult)
		{
			if (StudioAPI.InsideStudio)
			{
				return Disposable.Empty;
			}
			if (param == null)
			{
				throw new ArgumentNullException("param");
			}
			if (getAdvScript == null)
			{
				throw new ArgumentNullException("getAdvScript", "You need to return some sort of ADV script or picking the topic will crash the game. You can return a null if you don't want to show any ADV.");
			}
			if (getAdvResult == null)
			{
				throw new ArgumentNullException("getAdvResult", "You need to return some sort of ADV result. You can return a null if you don't want to add any stats.");
			}
			if (param.No < 100)
			{
				throw new ArgumentOutOfRangeException("param", param.No, "No has to be above 100");
			}
			TopicHooks.ApplyHooksIfNeeded();
			_customTopics.Add(param.No, new CustomTopicInfo(param, getAdvScript, getAdvResult));
			if (SingletonInitializer<ActionScene>.initialized && SingletonInitializer<ActionScene>.instance.topicDic != null)
			{
				SingletonInitializer<ActionScene>.instance.topicDic.Add(param.No, param);
			}
			return Disposable.Create((Action)delegate
			{
				_customTopics.Remove(param.No);
				SingletonInitializer<ActionScene>.instance.topicDic.Remove(param.No);
			});
		}

		/// <summary>
		/// Add topic to player's topic inventory/stock. Does nothing if the topic doesn't exist in <see cref="P:ActionScene.topicDic" />.
		/// Returns true if adding was successful, false if there are already 99 of this topic, or if 'amount' is negative and there are 0 of this topic.
		/// </summary>
		/// <param name="topicID">ID of the topic, as seen in ActionScene.instance.topicDic</param>
		/// <param name="showPopup">Should the "topic gained" popup be shown to the player (might not work outside of the roaming map and talk scenes, make sure to test)</param>
		/// <param name="amount">How much of the topic to add. Set to negative number to subtract. Range is -99 to 99 (player can only hold 99 of a single topic).</param>
		public static bool AddTopicToInventory(int topicID, bool showPopup = true, int amount = 1)
		{
			//IL_0074: Unknown result type (might be due to invalid IL or missing references)
			//IL_0079: Unknown result type (might be due to invalid IL or missing references)
			//IL_007b: Expected O, but got Unknown
			//IL_0080: Expected O, but got Unknown
			if (StudioAPI.InsideStudio)
			{
				return false;
			}
			if (amount < -99 || amount > 99)
			{
				throw new ArgumentOutOfRangeException("amount", amount, "Value must be between -99 and 99");
			}
			if (!SingletonInitializer<ActionScene>.initialized)
			{
				throw new InvalidOperationException("ActionScene is not initialized");
			}
			if (SingletonInitializer<ActionScene>.instance.topicDic.TryGetValue(topicID, out var value))
			{
				if (showPopup && !SingletonInitializer<InformationUI>.initialized)
				{
					showPopup = false;
				}
				Dictionary<int, TopicState> topicStock = Game.Player.topicStock;
				if (!topicStock.TryGetValue(topicID, out var value2))
				{
					int key = topicID;
					TopicState val = new TopicState();
					TopicState val2 = val;
					topicStock[key] = val;
					value2 = val2;
				}
				if (value2.Add(amount))
				{
					if (showPopup)
					{
						InformationUI.SetTopic(value.Name);
					}
					return true;
				}
				if (showPopup)
				{
					InformationUI.SetTopicFull();
				}
				return false;
			}
			KoikatuAPI.Logger.LogWarning((object)("Tried to add nonexisting topic ID=" + topicID));
			return false;
		}
	}
	/// <summary>
	/// Allows adding custom items to the main game shop.
	/// Items have to be registered while still in the title menu or earlier (before the player loads a save file or starts a new game).
	/// Only useful in the story mode.
	/// </summary>
	public static class StoreApi
	{
		/// <summary>
		/// Background color of the item (shows the rough type of the item: normal / unlock / lewd).
		/// </summary>
		public enum ShopBackground
		{
			/// <summary>
			/// Used for normal items that usually restock after day ends (e.g. conversation topics).
			/// </summary>
			Blue,
			/// <summary>
			/// Used for special items that usually don't restock after day ends (they might permanently unlock actions on the map or other features).
			/// </summary>
			Yellow,
			/// <summary>
			/// Used for lewd items that may be permanent unlocks (e.g. new touch options), or single use and restock after day ends (e.g. pills).
			/// </summary>
			Pink
		}

		/// <summary>
		/// Which shop tab to show the item in (day/night).
		/// </summary>
		public enum ShopType
		{
			/// <summary>
			/// Normal - sold in day shop / points store
			/// </summary>
			Normal,
			/// <summary>
			/// Lewd - sold in night shop / night only store
			/// </summary>
			NightOnly
		}

		private static class StoreHooks
		{
			private static bool _storehooked;

			public static void ApplyHooksIfNeeded()
			{
				//IL_0022: Unknown result type (might be due to invalid IL or missing references)
				//IL_0028: Expected O, but got Unknown
				//IL_0051: Unknown result type (might be due to invalid IL or missing references)
				//IL_005d: Expected O, but got Unknown
				//IL_0087: Unknown result type (might be due to invalid IL or missing references)
				//IL_0093: Expected O, but got Unknown
				//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
				//IL_00c9: Expected O, but got Unknown
				if (!_storehooked)
				{
					_storehooked = true;
					KoikatuAPI.Logger.LogDebug((object)"StoreHooks.ApplyHooks");
					Harmony val = new Harmony("StoreApi_Hooks");
					val.PatchMoveNext(AccessTools.Method(typeof(ShopView), "Start", (Type[])null, (Type[])null), null, null, new HarmonyMethod(typeof(StoreHooks), "ShopInitTpl", (Type[])null));
					val.PatchMoveNext(AccessTools.Method(typeof(ShopView), "Buy", (Type[])null, (Type[])null), null, null, new HarmonyMethod(typeof(StoreHooks), "OnBuyTpl", (Type[])null));
					val.Patch((MethodBase)AccessTools.Method(typeof(ShopView), "Conditions", (Type[])null, (Type[])null), new HarmonyMethod(typeof(StoreHooks), "ConditionCheckPrefix", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				}
			}

			public static IEnumerable<CodeInstruction> ShopInitTpl(IEnumerable<CodeInstruction> instructions)
			{
				//IL_0002: Unknown result type (might be due to invalid IL or missing references)
				//IL_002f: Unknown result type (might be due to invalid IL or missing references)
				//IL_0035: Expected O, but got Unknown
				//IL_0056: Unknown result type (might be due to invalid IL or missing references)
				//IL_005c: Expected O, but got Unknown
				//IL_007e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0084: Expected O, but got Unknown
				//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
				//IL_00c2: Expected O, but got Unknown
				return new CodeMatcher(instructions, (ILGenerator)null).MatchForward(false, (CodeMatch[])(object)new CodeMatch[3]
				{
					new CodeMatch((OpCode?)OpCodes.Call, (object)AccessTools.PropertyGetter(typeof(SingletonInitializer<ActionScene>), "instance"), (string)null),
					new CodeMatch((OpCode?)OpCodes.Callvirt, (object)AccessTools.PropertyGetter(typeof(ActionScene), "shopInfoTable"), (string)null),
					new CodeMatch((Func<CodeInstruction, bool>)((CodeInstruction instruction) => instruction.opcode == OpCodes.Callvirt && ((MethodInfo)instruction.operand).Name == "GetEnumerator"), (string)null)
				}).ThrowIfInvalid("foreach not found").Advance(1)
					.Insert((CodeInstruction[])(object)new CodeInstruction[1]
					{
						new CodeInstruction(OpCodes.Call, (object)AccessTools.Method(typeof(StoreHooks), "ShopInitHook", (Type[])null, (Type[])null))
					})
					.Instructions();
			}

			private static void ShopInitHook()
			{
				ShopView val = Object.FindObjectOfType<ShopView>();
				for (int i = 0; i < _customShopCategoryIcons.Count; i++)
				{
					Texture2D value = _customShopCategoryIcons[i];
					int key = i + 1000000;
					val.iconTable[key] = value;
				}
				Dictionary<int, Param> shopInfoTable = SingletonInitializer<ActionScene>.instance.shopInfoTable;
				foreach (Param customShopItem in _customShopItems)
				{
					KoikatuAPI.Logger.LogDebug((object)("Adding custom item " + customShopItem.Name + " to the shop"));
					if (shopInfoTable.ContainsKey(customShopItem.ID))
					{
						KoikatuAPI.Logger.LogWarning((object)$"Overwriting existing item ID={customShopItem.ID} with Name={customShopItem.Name}");
					}
					shopInfoTable[customShopItem.ID] = customShopItem;
				}
			}

			private static IEnumerable<CodeInstruction> OnBuyTpl(IEnumerable<CodeInstruction> instructions)
			{
				//IL_0002: Unknown result type (might be due to invalid IL or missing references)
				//IL_0031: Unknown result type (might be due to invalid IL or missing references)
				//IL_0037: Expected O, but got Unknown
				//IL_0054: Unknown result type (might be due to invalid IL or missing references)
				//IL_005a: Expected O, but got Unknown
				return new CodeMatcher(instructions, (ILGenerator)null).MatchForward(false, (CodeMatch[])(object)new CodeMatch[1]
				{
					new CodeMatch((OpCode?)OpCodes.Call, (object)AccessTools.Method(typeof(ShopView), "SetInteractable", (Type[])null, (Type[])null), (string)null)
				}).ThrowIfInvalid("SetInteractable not found").Insert((CodeInstruction[])(object)new CodeInstruction[2]
				{
					new CodeInstruction(OpCodes.Dup, (object)null),
					CodeInstruction.Call(typeof(StoreHooks), "OnBuyHook", (Type[])null, (Type[])null)
				})
					.Instructions();
			}

			private static void OnBuyHook(ShopItem itemBought)
			{
				KoikatuAPI.Logger.LogDebug((object)("Bought item " + ((Object)itemBought).name + " in shop"));
				if (_customShopBuyActions.TryGetValue(itemBought.param.ID, out var value) && value != null)
				{
					try
					{
						value(itemBought);
					}
					catch (Exception ex)
					{
						Debug.LogException(ex);
					}
				}
			}

			private static bool ConditionCheckPrefix(ref int __result, ShopView __instance, Param param)
			{
				if (param.ID < 1200 || param.InitType != -1)
				{
					return true;
				}
				__instance.player.buyNumTable.TryGetValue(param.ID, out var value);
				__result = param.Num - value;
				return false;
			}
		}

		private const int CustomCategoryIndexOffset = 1000000;

		private const int MinimumItemId = 1200;

		private static readonly List<Param> _customShopItems = new List<Param>();

		private static readonly Dictionary<int, Action<ShopItem>> _customShopBuyActions = new Dictionary<int, Action<ShopItem>>();

		private static readonly List<Texture2D> _customShopCategoryIcons = new List<Texture2D>();

		/// <summary>
		/// Register a new category of shop items (needed for adding custom icons to your shop items).
		/// After registering, use the return value of this method as your item's <see cref="F:ActionGame.ShopInfo.Param.Category" />.
		/// </summary>
		public static int RegisterShopItemCategory(Texture2D categoryIcon)
		{
			_customShopCategoryIcons.Add(categoryIcon);
			return _customShopCategoryIcons.Count - 1 + 1000000;
		}

		/// <summary>
		/// Registers a custom shop item.
		/// </summary>
		/// <param name="itemId">Unique ID of the shop item.
		/// This ID is used in the save file to keep track of purchases, so it has to always be the same between game starts (i.e. use a hardcoded number and never change it).
		/// Values below 1200 are reserved for the base game items. It's best to use values above 100000 just to be safe (be mindful of other mods, ID collisions are not handled).
		/// </param>
		/// <param name="itemName">Name of the item shown on the shop list.</param>
		/// <param name="explaination">Description of the item when hovering over it.</param>
		/// <param name="shopType">Which shop tab to show the item in (day/night).</param>
		/// <param name="itemBackground">Background color of the item (shows the rough type of the item: normal / unlock / lewd).</param>
		/// <param name="itemCategory">Category of the item, changes which icon is used.
		/// Default icons:
		/// 0 - Speech buble
		/// 1 - Seeds
		/// 2 - Egg in a nest
		/// 3 - Question mark
		/// 4 - Massager
		/// 5 - Vibe
		/// 6 - Onahole
		/// 7 - Perfume
		/// 8 - Drugs
		/// 9 - Book
		/// You can add custom icons by using <see cref="M:KKAPI.MainGame.StoreApi.RegisterShopItemCategory(UnityEngine.Texture2D)" />
		/// </param>
		/// <param name="stock">How many of this item are available to be bought.
		/// Number of bought items is stored in <see cref="P:SaveData.Player.buyNumTable" />, and if the stored value is equal or higher than this parameter then the item can't be bought any more.</param>
		/// <param name="resetsDaily">If true, item is rectocked daily. If false, it can only be bought once.
		/// If the item is set to restock every day:
		/// 1 - It will get its owned count reset to 0 at the start of a new day when you click the "Go out" button in your room. You will be able to buy the item again since you don't own any of it any more.
		/// 2 - For the duration of that day it will be placed in the <see cref="P:SaveData.WorldData.shopItemEffect" /> dictionary (key = ID of the item; value = number of the items).
		/// Basically, on the day the item was bought it will be counted in <see cref="P:SaveData.Player.buyNumTable" /> which this method uses, and on the next day it will be counted in <see cref="P:SaveData.WorldData.shopItemEffect" />, until it is completely removed on the day after that.
		/// </param>
		/// <param name="cost">How many koikatsu points this item costs to buy.</param>
		/// <param name="sort">Number used to sort items on the list. Larger number is lower on the list. Value of default items range from 0 to 200.</param>
		/// <param name="numText">Override the "You can buy x more of this item today" text shown below the name of the item. The string has to contain `{0}` in it (gets replaced with the number left). If null, the default game string is used (differs based on the value of resetsDaily).</param>
		/// <param name="onBought">Action to run right after the item was bought by the player (similar to how it pops up the "new topic" message right after buying topics in shop). You can use it to apply effects, or you can check if the item was bought later with <see cref="M:KKAPI.MainGame.StoreApi.GetItemAmountBought(System.Int32)" />. This is fired for each item bought (can't buy multiple items at once).</param>
		/// <returns>Dispose of the return value to remove the item. Warning: This is intended only for development use! This might not remove the item immediately or fully, and you might need to go back to title menu and load the game again for the changes to take effect. Disposing won't clear the item from inventory lists.</returns>
		public static IDisposable RegisterShopItem(int itemId, string itemName, string explaination, ShopType shopType, ShopBackground itemBackground, int itemCategory, int stock, bool resetsDaily, int cost, int sort = 300, string numText = null, Action<ShopItem> onBought = null)
		{
			//IL_0130: Unknown result type (might be due to invalid IL or missing references)
			//IL_0135: Unknown result type (might be due to invalid IL or missing references)
			//IL_013c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0143: Unknown result type (might be due to invalid IL or missing references)
			//IL_014a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0151: Unknown result type (might be due to invalid IL or missing references)
			//IL_0159: Unknown result type (might be due to invalid IL or missing references)
			//IL_0161: Unknown result type (might be due to invalid IL or missing references)
			//IL_0169: Unknown result type (might be due to invalid IL or missing references)
			//IL_0171: Unknown result type (might be due to invalid IL or missing references)
			//IL_017f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0187: Unknown result type (might be due to invalid IL or missing references)
			//IL_0190: Expected O, but got Unknown
			if (StudioAPI.InsideStudio)
			{
				return Disposable.Empty;
			}
			if (itemId < 1200)
			{
				throw new ArgumentOutOfRangeException("itemId", itemId, "Values below 1200 are reserved for the base game items");
			}
			if (itemName == null)
			{
				throw new ArgumentNullException("itemName");
			}
			if (explaination == null)
			{
				throw new ArgumentNullException("explaination");
			}
			if (!Enum.IsDefined(typeof(ShopType), shopType))
			{
				throw new ArgumentOutOfRangeException("shopType", shopType, "Invalid ShopType");
			}
			if (!Enum.IsDefined(typeof(ShopBackground), itemBackground))
			{
				throw new ArgumentOutOfRangeException("itemBackground", itemBackground, "Invalid ShopBackground");
			}
			if (stock < 0)
			{
				throw new ArgumentOutOfRangeException("stock", stock, "Value can't be negative");
			}
			if (cost < 0)
			{
				throw new ArgumentOutOfRangeException("cost", cost, "Value can't be negative");
			}
			if (itemCategory < 0 || (itemCategory > 9 && itemCategory < 1000000) || itemCategory >= 1000000 + _customShopCategoryIcons.Count)
			{
				throw new ArgumentOutOfRangeException("itemCategory", itemCategory, "itemCategory has to be in range of 0-9 for default categories, or it has to use an index returned from RegisterShopItemCategory.");
			}
			if (numText == null)
			{
				numText = (resetsDaily ? "本日残り{0}回" : "残り{0}個");
			}
			Param itemParams = new Param
			{
				ID = itemId,
				Name = itemName,
				Explan = explaination,
				Type = (int)shopType,
				BackGround = (int)itemBackground,
				Category = itemCategory,
				Num = stock,
				NumText = numText,
				InitType = ((!resetsDaily) ? (-1) : 0),
				Pt = cost,
				Sort = sort
			};
			IDisposable result = RegisterShopItem(itemParams);
			if (onBought != null)
			{
				_customShopBuyActions.Add(itemId, onBought);
			}
			return result;
		}

		/// <summary>
		/// Registers a new shop item. Check other RegisterShopItem overloads for more info.
		/// Warning: This overload skips most of the parameter checks! It's best to use the other overload instead.
		/// </summary>
		public static IDisposable RegisterShopItem(Param itemParams)
		{
			if (StudioAPI.InsideStudio)
			{
				return Disposable.Empty;
			}
			Param val = _customShopItems.Find((Param x) => x.ID == itemParams.ID);
			if (val != null)
			{
				throw new ArgumentException($"Could not add new shop item. The ID={itemParams.ID} is already being used by a custom item with Name={val.Name}");
			}
			if (SingletonInitializer<ActionScene>.initialized)
			{
				Dictionary<int, Param> shopInfoTable = SingletonInitializer<ActionScene>.instance.shopInfoTable;
				if (shopInfoTable != null && shopInfoTable.ContainsKey(itemParams.ID))
				{
					KoikatuAPI.Logger.LogWarning((object)$"Added item ID={itemParams.ID} is already being used by a base game item with Name={SingletonInitializer<ActionScene>.instance.shopInfoTable[itemParams.ID].Name}");
				}
			}
			_customShopItems.Add(itemParams);
			StoreHooks.ApplyHooksIfNeeded();
			return Disposable.Create((Action)delegate
			{
				_customShopItems.Remove(itemParams);
			});
		}

		/// <summary>
		/// Check if store item with this ID was ever bought in the game. This is saved globally and will stay true after first time the item is bought (can work as a permanent global unlock, it works in Free H).
		/// </summary>
		public static bool WasItemBoughtGlobal(int itemId)
		{
			if (StudioAPI.InsideStudio)
			{
				return false;
			}
			GlobalData globalData = Game.globalData;
			return ((globalData == null) ? ((bool?)null) : globalData.buyList?.Contains(itemId)) == true;
		}

		/// <summary>
		/// Set if store item with this ID was ever bought in the game. This is saved globally and will stay true after first time the item is bought (can work as a permanent global unlock, it works in Free H).
		/// Returns true if the previous value was different than wasBought, false if it was the same.
		/// </summary>
		public static bool SetItemBoughtGlobal(int itemId, bool wasBought)
		{
			if (StudioAPI.InsideStudio)
			{
				return false;
			}
			if (!wasBought)
			{
				return Game.globalData.buyList.Remove(itemId);
			}
			return Game.globalData.buyList.Add(itemId);
		}

		/// <summary>
		/// Check how many store items with this ID were bought on this save file.
		/// This value can be manually changed with <see cref="M:KKAPI.MainGame.StoreApi.SetItemAmountBought(System.Int32,System.Int32)" />.
		/// This can be used as an inventory, just be careful to avoid ID conflicts with real existing items.
		/// If the item is set to restock every day it will get its count reset to 0 at the start of a new day when you click the "Go out" button in your room.
		/// You can use <see cref="M:KKAPI.MainGame.StoreApi.GetShopItemEffect(System.Int32)" /> to check which restockable items were bought on the previous day.
		/// </summary>
		public static int GetItemAmountBought(int itemId)
		{
			if (StudioAPI.InsideStudio)
			{
				return 0;
			}
			if (Game.Player != null && Game.Player.buyNumTable != null && Game.Player.buyNumTable.TryGetValue(itemId, out var value))
			{
				return value;
			}
			return 0;
		}

		/// <summary>
		/// Check how many store items with this ID were bought on this save file on the previous day.
		/// Only works with items set as resetsDaily=true (restock every day).
		/// Updates when player clicks "Go out" at the start of day. Immediately after buying (before new day start) you can use <see cref="M:KKAPI.MainGame.StoreApi.GetItemAmountBought(System.Int32)" /> instead.
		/// </summary>
		public static int GetShopItemEffect(int itemId)
		{
			if (StudioAPI.InsideStudio)
			{
				return 0;
			}
			if (Game.Player != null)
			{
				WorldData saveData = Game.saveData;
				if (((saveData != null) ? saveData.shopItemEffect : null) != null && Game.saveData.shopItemEffect.TryGetValue(itemId, out var value))
				{
					return value;
				}
			}
			return 0;
		}

		/// <summary>
		/// Set how many store items with this id were bought. This is used by the store to keep track of how many of each item is still available for purchase.
		/// This value can be read with <see cref="M:KKAPI.MainGame.StoreApi.GetItemAmountBought(System.Int32)" />.
		/// This be used as an inventory, just be careful to avoid ID conflicts with real existing items.
		/// </summary>
		public static void SetItemAmountBought(int itemId, int amount)
		{
			if (!StudioAPI.InsideStudio)
			{
				Dictionary<int, int> buyNumTable = Game.Player.buyNumTable;
				buyNumTable[itemId] = amount;
			}
		}

		/// <summary>
		/// Decrease amount of owned/bought shop items with this id.
		/// The amount is decreased by the <paramref name="amountDecrease" /> parameter (the amount never goes below 0).
		/// The final amount is returned (after being decreased and clamped). The amount can also be read later with <see cref="M:KKAPI.MainGame.StoreApi.GetItemAmountBought(System.Int32)" />.
		/// This be used as an inventory, just be careful to avoid ID conflicts with real existing items.
		/// </summary>
		public static int DecreaseItemAmountBought(int itemId, int amountDecrease = 1)
		{
			if (StudioAPI.InsideStudio)
			{
				return 0;
			}
			int num = Mathf.Max(0, GetItemAmountBought(itemId) - amountDecrease);
			SetItemAmountBought(itemId, num);
			return num;
		}
	}
	/// <summary>
	/// Arguments used with main game save/load events.
	/// </summary>
	public sealed class GameSaveLoadEventArgs : EventArgs
	{
		/// <summary>
		/// Name of the safe file.
		/// </summary>
		public string FileName { get; }

		/// <summary>
		/// Full filename of the save file.
		/// </summary>
		public string FullFilename => System.IO.Path.Combine(Path, FileName);

		/// <summary>
		/// Path to which the save file will be written.
		/// </summary>
		public string Path { get; }

		/// <summary>
		/// Create a new instance
		/// </summary>
		public GameSaveLoadEventArgs(string path, string fileName)
		{
			Path = path;
			FileName = fileName;
		}
	}
	/// <summary>
	/// Provides API for interfacing with the main game. It is useful mostly in the actual game, but some
	/// functions will work outside of it (for example in FreeH).
	/// </summary>
	public static class GameAPI
	{
		/// <summary>
		/// Event data for day changes in main game.
		/// </summary>
		public class DayChangeEventArgs : EventArgs
		{
			/// <summary>
			/// Day that was changed to.
			/// </summary>
			public Week NewDay { get; }

			/// <summary>
			/// Create a new instance
			/// </summary>
			public DayChangeEventArgs(Week newDay)
			{
				//IL_0007: Unknown result type (might be due to invalid IL or missing references)
				//IL_0008: Unknown result type (might be due to invalid IL or missing references)
				NewDay = newDay;
			}
		}

		/// <summary>
		/// Event data for period changes within a day in main game.
		/// </summary>
		public class PeriodChangeEventArgs : EventArgs
		{
			/// <summary>
			/// Period that was changed to.
			/// </summary>
			public Type NewPeriod { get; }

			/// <summary>
			/// Create a new instance
			/// </summary>
			public PeriodChangeEventArgs(Type period)
			{
				//IL_0007: Unknown result type (might be due to invalid IL or missing references)
				//IL_0008: Unknown result type (might be due to invalid IL or missing references)
				NewPeriod = period;
			}
		}

		private class Hooks
		{
			public static void SetupHooks(Harmony hi)
			{
				//IL_004c: Unknown result type (might be due to invalid IL or missing references)
				//IL_0059: Expected O, but got Unknown
				//IL_007f: Unknown result type (might be due to invalid IL or missing references)
				//IL_008c: Expected O, but got Unknown
				//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
				//IL_00bf: Expected O, but got Unknown
				hi.PatchAll(typeof(Hooks));
				Type type = Type.GetType("VRHScene, Assembly-CSharp");
				if (type != null)
				{
					hi.Patch((MethodBase)AccessTools.Method(type, "Start", (Type[])null, (Type[])null), (HarmonyMethod)null, new HarmonyMethod(AccessTools.Method(typeof(Hooks), "StartProcPostVR", (Type[])null, (Type[])null)), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
					hi.Patch((MethodBase)AccessTools.Method(type, "EndProc", (Type[])null, (Type[])null), (HarmonyMethod)null, new HarmonyMethod(AccessTools.Method(typeof(Hooks), "EndProcPost", (Type[])null, (Type[])null)), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
					hi.Patch((MethodBase)AccessTools.Method(type, "OnBack", (Type[])null, (Type[])null), (HarmonyMethod)null, new HarmonyMethod(AccessTools.Method(typeof(Hooks), "EndProcPost", (Type[])null, (Type[])null)), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
				}
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Game), "Load", new Type[] { typeof(string) })]
			public static void LoadHook(string fileName)
			{
				OnGameBeingLoaded(WorldData.Path + "/", fileName);
			}

			[HarmonyPrefix]
			[HarmonyPatch(typeof(WorldData), "Save", new Type[]
			{
				typeof(string),
				typeof(string)
			})]
			public static void SaveHook(string path, string fileName)
			{
				GameBeingSaved = true;
				OnGameBeingSaved(path, fileName);
			}

			[HarmonyFinalizer]
			[HarmonyPatch(typeof(WorldData), "Save", new Type[]
			{
				typeof(string),
				typeof(string)
			})]
			public static void SaveHookPost()
			{
				GameBeingSaved = false;
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(HSceneProc), "Start")]
			public static void StartProcPost(MonoBehaviour __instance, ref IEnumerator __result)
			{
				IEnumerator enumerator = __result;
				__result = new IEnumerator[2]
				{
					enumerator,
					OnHStart(__instance)
				}.GetEnumerator();
			}

			public static void StartProcPostVR(MonoBehaviour __instance, ref UniTask __result)
			{
				//IL_000e: Unknown result type (might be due to invalid IL or missing references)
				//IL_0013: Unknown result type (might be due to invalid IL or missing references)
				//IL_0015: Unknown result type (might be due to invalid IL or missing references)
				//IL_0022: Unknown result type (might be due to invalid IL or missing references)
				//IL_0027: Unknown result type (might be due to invalid IL or missing references)
				//IL_002c: Unknown result type (might be due to invalid IL or missing references)
				UniTask val = __result;
				__result = UniTask<Coroutine>.op_Implicit(UniTaskExtensions.ContinueWith<Coroutine>(val, (Func<Coroutine>)(() => __instance.StartCoroutine(OnHStart(__instance)))));
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(HSceneProc), "NewHeroineEndProc")]
			[HarmonyPatch(typeof(HSceneProc), "EndProc")]
			public static void EndProcPost(MonoBehaviour __instance)
			{
				OnHEnd(__instance);
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Cycle), "Change", new Type[] { typeof(Type) })]
			public static void CycleChangeTypeHook(Type type)
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				OnPeriodChange(type);
			}

			[HarmonyPostfix]
			[HarmonyPatch(typeof(Cycle), "Change", new Type[] { typeof(Week) })]
			public static void CycleChangeWeekHook(Week week)
			{
				//IL_0000: Unknown result type (might be due to invalid IL or missing references)
				OnDayChange(week);
			}
		}

		private static readonly Dictionary<GameCustomFunctionController, string> _registeredHandlers = new Dictionary<GameCustomFunctionController, string>();

		private static GameObject _functionControllerContainer;

		private static readonly IList<string> _newGameDetectionScenes = new List<string>(new string[4] { "Title", "EntryPlayer", "ClassRoomSelect", "Action" });

		private static int _newGameDetectionIndex = -1;

		/// <summary>
		/// True if any sort of H scene is currently loaded.
		/// </summary>
		public static bool InsideHScene { get; private set; }

		/// <summary>
		/// True if the game is in process of being saved.
		/// </summary>
		public static bool GameBeingSaved { get; private set; }

		/// <summary>
		/// Fired after an H scene is loaded. Can be both in the main game and in free h.
		/// Runs immediately after all <see cref="T:KKAPI.MainGame.GameCustomFunctionController" /> objects trigger their events.
		/// </summary>
		public static event EventHandler StartH;

		/// <summary>
		/// Fired after an H scene is ended, but before it is unloaded. Can be both in the main game and in free h.
		/// Runs immediately after all <see cref="T:KKAPI.MainGame.GameCustomFunctionController" /> objects trigger their events.
		/// </summary>
		public static event EventHandler EndH;

		/// <summary>
		/// Fired right after a game save is succesfully loaded.
		/// Runs immediately after all <see cref="T:KKAPI.MainGame.GameCustomFunctionController" /> objects trigger their events.
		/// </summary>
		public static event EventHandler<GameSaveLoadEventArgs> GameLoad;

		/// <summary>
		/// Fired right before the game state is saved to file.
		/// Runs immediately after all <see cref="T:KKAPI.MainGame.GameCustomFunctionController" /> objects trigger their events.
		/// </summary>
		public static event EventHandler<GameSaveLoadEventArgs> GameSave;

		/// <summary>
		/// Triggered when the current day changes in story mode.
		/// Runs immediately after all <see cref="T:KKAPI.MainGame.GameCustomFunctionController" /> objects trigger their events.
		/// </summary>
		public static event EventHandler<DayChangeEventArgs> DayChange;

		/// <summary>
		/// Triggered when the current time of the day changes in story mode.
		/// Runs immediately after all <see cref="T:KKAPI.MainGame.GameCustomFunctionController" /> objects trigger their events.
		/// </summary>
		public static event EventHandler<PeriodChangeEventArgs> PeriodChange;

		/// <summary>
		/// Triggered when a new game is started in story mode.
		/// Runs immediately after all <see cref="T:KKAPI.MainGame.GameCustomFunctionController" /> objects trigger their events.
		/// </summary>
		public static event EventHandler NewGame;

		/// <summary>
		/// Get all registered behaviours for the game.
		/// </summary>
		public static IEnumerable<GameCustomFunctionController> GetBehaviours()
		{
			return _registeredHandlers.Keys.AsEnumerable();
		}

		/// <summary>
		/// Get the first controller that was registered with the specified extendedDataId.
		/// </summary>
		public static GameCustomFunctionController GetRegisteredBehaviour(string extendedDataId)
		{
			return (from registration in _registeredHandlers
				where string.Equals(registration.Value, extendedDataId, StringComparison.Ordinal)
				select registration.Key).FirstOrDefault();
		}

		/// <summary>
		/// Get the first controller of the specified type that was registered. The type has to be an exact match.
		/// </summary>
		public static GameCustomFunctionController GetRegisteredBehaviour(Type controllerType)
		{
			return (from registration in _registeredHandlers
				where ((object)registration.Key).GetType() == controllerType
				select registration.Key).FirstOrDefault();
		}

		/// <summary>
		/// Get the first controller of the specified type that was registered with the specified extendedDataId. The type has to be an exact match.
		/// </summary>
		public static GameCustomFunctionController GetRegisteredBehaviour(Type controllerType, string extendedDataId)
		{
			return (from registration in _registeredHandlers
				where string.Equals(registration.Value, extendedDataId, StringComparison.Ordinal) && ((object)registration.Key).GetType() == controllerType
				select registration.Key).FirstOrDefault();
		}

		/// <summary>
		/// Register new functionality that will be added to main game. Offers easy API for custom main game logic.
		/// All you have to do is create a type that inherits from <see cref="T:KKAPI.MainGame.GameCustomFunctionController" />&gt;
		/// (don't make instances, the API will make them for you). Warning: The custom controller is immediately
		/// created when it's registered, but its OnGameLoad method is not called until a game actually loads.
		/// This might mean that if the registration happens too late you will potentially miss some load events.
		/// </summary>
		/// <typeparam name="T">Type with your custom logic to add to a character</typeparam>
		/// <param name="extendedDataId">Extended data ID used by this behaviour. Set to null if not used.</param>
		public static void RegisterExtraBehaviour<T>(string extendedDataId) where T : GameCustomFunctionController, new()
		{
			if (!StudioAPI.InsideStudio)
			{
				T val = _functionControllerContainer.AddComponent<T>();
				val.ExtendedDataId = extendedDataId;
				_registeredHandlers.Add(val, extendedDataId);
			}
		}

		/// <summary>
		/// Register a new action icon / action point in roaming mode (like the icons for training/studying, club report screen, peeping).
		/// Dispose the return value to remove the icon.
		/// Icon templates can be found here https://gitgoon.dev/IllusionMods/IllusionModdingAPI/tree/master/src/KKSAPI/MainGame/ActionIcons
		/// </summary>
		/// <param name="mapNo">Identification number of the map the icon should be spawned on</param>
		/// <param name="position">Position of the icon. All default icons are spawned at y=0, but different heights work fine to a degree.
		/// You can figure out the position by walking to it and getting the player position with RUE.</param>
		/// <param name="icon">Icon shown at the top of the action point. It should be pure white, use the <paramref name="color" /> parameter to change the color instead.</param>
		/// <param name="color">Color of the action point.</param>
		/// <param name="popupText">Text shown at the bottom of the screen when player is close to the action point.</param>
		/// <param name="onOpen">Action triggered when player clicks the icon (If you want to open your own menu, use <see cref="M:KKAPI.MainGame.GameExtensions.SetIsCursorLock(ActionScene,System.Boolean)" />
		/// to enable mouse cursor and hide the action icon to prevent it from being clicked again.).</param>
		/// <param name="onCreated">Optional action to run after the icon is created.
		/// Use to attach extra code to the icon, e.g. by using <see cref="M:UniRx.Triggers.ObservableTriggerExtensions.UpdateAsObservable(UnityEngine.Component)" /> and similar methods.</param>
		/// <param name="delayed">Should the icon be spawned every time the map is entered</param>
		/// <param name="immediate">Should the icon be spawned immediately if the player is on the correct map</param>
		public static IDisposable AddActionIcon(int mapNo, Vector3 position, Texture icon, Color color, string popupText, Action onOpen, Action<TriggerEnterExitEvent> onCreated = null, bool delayed = true, bool immediate = false)
		{
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			//IL_0010: Unknown result type (might be due to invalid IL or missing references)
			if (StudioAPI.InsideStudio)
			{
				return Disposable.Empty;
			}
			return CustomActionIcon.AddActionIcon(mapNo, position, icon, color, popupText, onOpen, onCreated, delayed, immediate);
		}

		/// <summary>
		/// Register a new touch icon in talk scenes in roaming mode (like the touch and look buttons on top right when talking to a character).
		/// Dispose the return value to remove the icon.
		/// Icon templates can be found here https://gitgoon.dev/IllusionMods/IllusionModdingAPI/tree/master/src/KKAPI/MainGame/TouchIcons
		/// By default this functions as a simple button. If you want to turn this into a toggle you have to manually switch button.image.sprite as needed.
		/// </summary>
		/// <param name="icon">Icon shown by default</param>
		/// <param name="onCreated">Action to run after the icon is created.
		/// Use to subscribe to the onClick event and/or attach extra code to the button, e.g. by using <see cref="M:UniRx.Triggers.ObservableTriggerExtensions.UpdateAsObservable(UnityEngine.Component)" /> and similar methods.</param>
		/// <param name="row">Row of the button, counted from top at 0. Buttons are added from right to left. Row has to be between 0 and 5, but 0 to 2 are recommended.</param>
		/// <param name="order">Order of the buttons in a row. Lower value is placed more to the right. By default order of adding the icons is used.</param>
		public static IDisposable AddTouchIcon(Sprite icon, Action<Button> onCreated, int row = 1, int order = 0)
		{
			if (StudioAPI.InsideStudio)
			{
				return Disposable.Empty;
			}
			return CustomTalkSceneTouchIcon.AddTouchIcon(icon, onCreated, row, order);
		}

		/// <summary>
		/// Register a new conversation button in talk scenes in roaming mode.
		/// (the white buttons you get when you click on the buttons on the right when talking to someone, for example "Confess", "Excercise together")
		/// Dispose the return value to remove the button (It will not be created anymore and have to be re-added. If inside a talk scene the button will be removed immediately).
		/// </summary>
		/// <param name="text">Text of the new button.</param>
		/// <param name="onCreated">Action to run after the icon is created.
		/// Use to subscribe to the onClick event and/or attach extra code to the button, e.g. by using <see cref="M:UniRx.Triggers.ObservableTriggerExtensions.UpdateAsObservable(UnityEngine.Component)" /> and similar methods.</param>
		/// <param name="targetMenu">Which submenu to put your button under (from the 3 buttons on right, only top and bottom buttons can be used here).</param>
		[Obsolete("Not implemented yet")]
		public static IDisposable AddTalkButton(string text, Action<Button> onCreated, TalkSceneActionKind targetMenu)
		{
			throw new NotImplementedException("Not implemented yet");
		}

		internal static void Init(bool insideStudio)
		{
			//IL_0013: Unknown result type (might be due to invalid IL or missing references)
			//IL_0019: Expected O, but got Unknown
			//IL_0044: Unknown result type (might be due to invalid IL or missing references)
			//IL_004e: Expected O, but got Unknown
			if (insideStudio)
			{
				return;
			}
			Harmony val = new Harmony(typeof(GameAPI).FullName);
			Hooks.SetupHooks(val);
			val.PatchAll(typeof(CustomActionIcon));
			val.PatchAll(typeof(CustomTalkSceneTouchIcon));
			_functionControllerContainer = new GameObject("GameCustomFunctionController Zoo");
			_functionControllerContainer.transform.SetParent(Chainloader.ManagerObject.transform, false);
			SceneManager.sceneLoaded += delegate(Scene arg0, LoadSceneMode mode)
			{
				if (((Scene)(ref arg0)).name == "HotelMyroom" && Scene.LoadSceneName != "H")
				{
					foreach (KeyValuePair<GameCustomFunctionController, string> registeredHandler in _registeredHandlers)
					{
						try
						{
							registeredHandler.Key.OnEnterHotelMyroomMenu();
						}
						catch (Exception ex)
						{
							KoikatuAPI.Logger.LogError((object)ex);
						}
					}
				}
			};
			SceneManager.activeSceneChanged += delegate(Scene scene1, Scene scene2)
			{
				int num = _newGameDetectionScenes.IndexOf(((Scene)(ref scene2)).name);
				if (num != -1 && NullCheck.IsNullOrWhiteSpace(((Scene)(ref scene1)).name) && (num == _newGameDetectionIndex + 1 || num == _newGameDetectionIndex - 1))
				{
					_newGameDetectionIndex = num;
					if (_newGameDetectionIndex + 1 == _newGameDetectionScenes.Count)
					{
						_newGameDetectionIndex = -1;
						OnNewGame();
					}
				}
				else
				{
					_newGameDetectionIndex = -1;
				}
			};
			if (KoikatuAPI.EnableDebugLogging)
			{
				RegisterExtraBehaviour<TestGameFunctionController>(null);
			}
		}

		private static void OnGameBeingLoaded(string path, string fileName)
		{
			GameSaveLoadEventArgs e = new GameSaveLoadEventArgs(path, fileName);
			foreach (KeyValuePair<GameCustomFunctionController, string> registeredHandler in _registeredHandlers)
			{
				try
				{
					registeredHandler.Key.OnGameLoad(e);
				}
				catch (Exception ex)
				{
					KoikatuAPI.Logger.LogError((object)ex);
				}
			}
			try
			{
				GameAPI.GameLoad?.Invoke(KoikatuAPI.Instance, e);
			}
			catch (Exception ex2)
			{
				KoikatuAPI.Logger.LogError((object)ex2);
			}
		}

		private static void OnGameBeingSaved(string path, string fileName)
		{
			GameSaveLoadEventArgs e = new GameSaveLoadEventArgs(path, fileName);
			foreach (KeyValuePair<GameCustomFunctionController, string> registeredHandler in _registeredHandlers)
			{
				try
				{
					registeredHandler.Key.OnGameSave(e);
				}
				catch (Exception ex)
				{
					KoikatuAPI.Logger.LogError((object)ex);
				}
			}
			try
			{
				GameAPI.GameSave?.Invoke(KoikatuAPI.Instance, e);
			}
			catch (Exception ex2)
			{
				KoikatuAPI.Logger.LogError((object)ex2);
			}
		}

		private static void OnHEnd(MonoBehaviour baseLoader)
		{
			HSceneProc val = (HSceneProc)(object)((baseLoader is HSceneProc) ? baseLoader : null);
			HFlag hFlag = val?.flags ?? Object.FindObjectOfType<HFlag>();
			foreach (KeyValuePair<GameCustomFunctionController, string> registeredHandler in _registeredHandlers)
			{
				try
				{
					registeredHandler.Key.OnEndH(baseLoader, hFlag, val == null);
				}
				catch (Exception ex)
				{
					KoikatuAPI.Logger.LogError((object)ex);
				}
			}
			try
			{
				GameAPI.EndH?.Invoke(KoikatuAPI.Instance, EventArgs.Empty);
			}
			catch (Exception ex2)
			{
				KoikatuAPI.Logger.LogError((object)ex2);
			}
			InsideHScene = false;
		}

		private static IEnumerator OnHStart(MonoBehaviour baseLoader)
		{
			InsideHScene = true;
			yield return null;
			HSceneProc val = (HSceneProc)(object)((baseLoader is HSceneProc) ? baseLoader : null);
			HFlag hFlag = val?.flags ?? Object.FindObjectOfType<HFlag>();
			foreach (KeyValuePair<GameCustomFunctionController, string> registeredHandler in _registeredHandlers)
			{
				try
				{
					registeredHandler.Key.OnStartH(baseLoader, hFlag, val == null);
				}
				catch (Exception ex)
				{
					KoikatuAPI.Logger.LogError((object)ex);
				}
			}
			try
			{
				GameAPI.StartH?.Invoke(KoikatuAPI.Instance, EventArgs.Empty);
			}
			catch (Exception ex2)
			{
				KoikatuAPI.Logger.LogError((object)ex2);
			}
		}

		private static void OnDayChange(Week day)
		{
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			//IL_005c: Unknown result type (might be due to invalid IL or missing references)
			foreach (KeyValuePair<GameCustomFunctionController, string> registeredHandler in _registeredHandlers)
			{
				try
				{
					registeredHandler.Key.OnDayChange(day);
				}
				catch (Exception ex)
				{
					KoikatuAPI.Logger.LogError((object)ex);
				}
			}
			try
			{
				GameAPI.DayChange?.Invoke(KoikatuAPI.Instance, new DayChangeEventArgs(day));
			}
			catch (Exception ex2)
			{
				KoikatuAPI.Logger.LogError((object)ex2);
			}
		}

		private static void OnPeriodChange(Type period)
		{
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			//IL_005c: Unknown result type (might be due to invalid IL or missing references)
			foreach (KeyValuePair<GameCustomFunctionController, string> registeredHandler in _registeredHandlers)
			{
				try
				{
					registeredHandler.Key.OnPeriodChange(period);
				}
				catch (Exception ex)
				{
					KoikatuAPI.Logger.LogError((object)ex);
				}
			}
			try
			{
				GameAPI.PeriodChange?.Invoke(KoikatuAPI.Instance, new PeriodChangeEventArgs(period));
			}
			catch (Exception ex2)
			{
				KoikatuAPI.Logger.LogError((object)ex2);
			}
		}

		private static void OnNewGame()
		{
			foreach (KeyValuePair<GameCustomFunctionController, string> registeredHandler in _registeredHandlers)
			{
				try
				{
					registeredHandler.Key.OnNewGame();
				}
				catch (Exception ex)
				{
					KoikatuAPI.Logger.LogError((object)ex);
				}
			}
			try
			{
				GameAPI.NewGame?.Invoke(KoikatuAPI.Instance, EventArgs.Empty);
			}
			catch (Exception ex2)
			{
				KoikatuAPI.Logger.LogError((object)ex2);
			}
		}

		/// <summary>
		/// Gets the ActionControl instance if it's initialized, null otherwise
		/// </summary>
		public static ActionControl GetActionControl()
		{
			if (!SingletonInitializer<ActionControl>.initialized)
			{
				return null;
			}
			return SingletonInitializer<ActionControl>.instance;
		}

		/// <summary>
		/// Gets the ADVScene instance if it's initialized, null otherwise
		/// </summary>
		public static ADVScene GetADVScene()
		{
			if (!SingletonInitializer<ActionControl>.initialized)
			{
				return null;
			}
			ActionScene actionScene = SingletonInitializer<ActionControl>.instance.actionScene;
			if (actionScene == null)
			{
				return null;
			}
			return actionScene.AdvScene;
		}

		/// <summary>
		/// Gets the ActionScene instance if it's initialized, null otherwise
		/// </summary>
		public static ActionScene GetActionScene()
		{
			if (!SingletonInitializer<ActionControl>.initialized)
			{
				return null;
			}
			return SingletonInitializer<ActionControl>.instance.actionScene;
		}

		/// <summary>
		/// Gets the TalkScene instance if it's initialized, null otherwise
		/// </summary>
		public static TalkScene GetTalkScene()
		{
			if (!SingletonInitializer<TalkScene>.initialized)
			{
				return null;
			}
			return SingletonInitializer<TalkScene>.instance;
		}

		/// <summary>
		/// Find heroine that is currently in focus (in a talk or adv scene, leading girl in H scene).
		/// null if not found.
		/// </summary>
		public static Heroine GetCurrentHeroine()
		{
			HFlag val = Object.FindObjectOfType<HFlag>();
			if ((Object)(object)val != (Object)null)
			{
				return val.GetLeadingHeroine();
			}
			ADVScene aDVScene = GetADVScene();
			if ((Object)(object)aDVScene != (Object)null)
			{
				MonoBehaviour nowScene = aDVScene.nowScene;
				TalkScene val2 = (TalkScene)(object)((nowScene is TalkScene) ? nowScene : null);
				if (val2 != null && val2.targetHeroine != null)
				{
					return val2.targetHeroine;
				}
				if ((Object)(object)aDVScene.Scenario != (Object)null && aDVScene.Scenario.currentHeroine != null)
				{
					return aDVScene.Scenario.currentHeroine;
				}
			}
			TalkScene talkScene = GetTalkScene();
			if ((Object)(object)talkScene != (Object)null)
			{
				Heroine targetHeroine = talkScene.targetHeroine;
				if (targetHeroine != null)
				{
					return targetHeroine;
				}
			}
			SortedDictionary<int, ChaControl> dictEntryChara = Character.dictEntryChara;
			if (dictEntryChara != null && dictEntryChara.Count > 0)
			{
				return Character.dictEntryChara[0]?.GetHeroine();
			}
			return null;
		}
	}
	/// <summary>
	/// Base type for custom game extensions.
	/// It provides many useful methods that abstract away the nasty hooks needed to figure out when the state of the game
	/// changes.
	///
	/// This controller is a MonoBehaviour that is created upon registration in <see cref="M:KKAPI.MainGame.GameAPI.RegisterExtraBehaviour``1(System.String)" />.
	/// The controller is created only once. If it's created too late it might miss some events.
	/// It's recommended to register controllers in your Start method.
	/// </summary>
	public abstract class GameCustomFunctionController : MonoBehaviour
	{
		private static Cycle _cycle;

		/// <summary>
		/// Extended save ID used by this function controller
		/// </summary>
		public string ExtendedDataId { get; internal set; }

		/// <summary>
		/// Get extended data based on supplied ExtendedDataId. When in chara maker loads data from character that's being loaded. 
		/// </summary>
		public PluginData GetExtendedData()
		{
			if (ExtendedDataId == null)
			{
				throw new ArgumentException("ExtendedDataId");
			}
			return ExtendedSave.GetExtendedDataById(Game.saveData, ExtendedDataId);
		}

		/// <summary>
		/// Save your custom data to the character card under the ID you specified when registering this controller.
		/// </summary>
		/// <param name="data">Your custom data to be written to the character card. Can be null to remove the data.</param>
		public void SetExtendedData(PluginData data)
		{
			if (ExtendedDataId == null)
			{
				throw new ArgumentException("ExtendedDataId");
			}
			ExtendedSave.SetExtendedDataById(Game.saveData, ExtendedDataId, data);
		}

		protected internal virtual void OnEndH(MonoBehaviour proc, HFlag hFlag, bool vr)
		{
		}

		/// <summary>
		/// Triggered when the night menu is entered at the end of the day (screen where you can save and load the game).
		/// You can use <see cref="M:KKAPI.MainGame.GameCustomFunctionController.GetCycle" /> to see what day it is as well as other game state.
		/// </summary>
		protected internal virtual void OnEnterHotelMyroomMenu()
		{
		}

		/// <summary>
		/// Triggered right after game state was loaded from a file. Some things might still be uninitialized.
		/// </summary>
		protected internal virtual void OnGameLoad(GameSaveLoadEventArgs args)
		{
		}

		/// <summary>
		/// Triggered right before game state is saved to a file.
		/// </summary>
		protected internal virtual void OnGameSave(GameSaveLoadEventArgs args)
		{
		}

		protected internal virtual void OnStartH(MonoBehaviour proc, HFlag hFlag, bool vr)
		{
		}

		/// <summary>
		/// Get the current game Cycle object, if it exists.
		/// </summary>
		protected static Cycle GetCycle()
		{
			if ((Object)(object)_cycle == (Object)null)
			{
				_cycle = Object.FindObjectOfType<Cycle>();
			}
			return _cycle;
		}

		/// <summary>
		/// Triggered when the current day changes in story mode.
		/// </summary>
		protected internal virtual void OnDayChange(Week day)
		{
		}

		/// <summary>
		/// Triggered when the current time of the day changes in story mode.
		/// </summary>
		protected internal virtual void OnPeriodChange(Type period)
		{
		}

		/// <summary>
		/// Triggered when a new game is started in story mode.
		/// </summary>
		protected internal virtual void OnNewGame()
		{
		}
	}
	/// <summary>
	/// Specifies the 3 buttons on the right when talking to a girl (the ones that you click to get a list of conversation topics)
	/// </summary>
	public enum TalkSceneActionKind
	{
		/// <summary>
		/// Top button, speak to the character about something.
		/// </summary>
		Talk,
		/// <summary>
		/// Middle button, listen to the character. Warning: You can't add custom buttons to this!
		/// </summary>
		Listen,
		/// <summary>
		/// Bottom button, ask the character to do something together, e.g. go exercise.
		/// </summary>
		Event
	}
	/// <summary>
	/// Utility methods for use with TalkScenes in main game roaming mode
	/// </summary>
	public static class TalkSceneUtils
	{
		/// <summary>
		/// Where to touch. Same as clicking on the character with your mouse.
		/// </summary>
		public enum TouchLocation
		{
			/// <summary>
			/// Works in both Touch kinds
			/// </summary>
			Head,
			/// <summary>
			/// Only works with Touch kind
			/// </summary>
			Cheek,
			/// <summary>
			/// Only works with Touch kind
			/// </summary>
			HandL,
			/// <summary>
			/// Only works with Touch kind
			/// </summary>
			HandR,
			/// <summary>
			/// Works in both Touch kinds
			/// </summary>
			MuneL,
			/// <summary>
			/// Works in both Touch kinds
			/// </summary>
			MuneR
		}

		/// <summary>
		/// How to touch. Represents the eye and hand buttons at top right corner.
		/// </summary>
		public enum TouchKind
		{
			/// <summary>
			/// Mild reaction, doesn't work with some TouchLocations
			/// </summary>
			Look,
			/// <summary>
			/// Major reaction, works with all TouchLocations
			/// </summary>
			Touch
		}

		/// <summary>
		/// Get scenario data for a specified girl. The data is inside abdata\adv\scenario.
		/// </summary>
		/// <example>
		/// var senarioData = TalkSceneUtils.GetSenarioData(talkScene.targetHeroine, "42"); // 42 - angry event
		/// </example>
		/// <param name="girl">Girl to get the scenario data for</param>
		/// <param name="asset">Scenario name as seen inside the bundles</param>
		public static List<Param> GetSenarioData(Heroine girl, string asset)
		{
			string[] files = Directory.GetFiles(Path.Combine(Paths.GameRootPath, "abdata\\adv\\scenario\\" + girl.ChaName), "??.unity3d");
			string[] array = files;
			foreach (string path in array)
			{
				AssetBundleLoadAssetOperation val = AssetBundleManager.LoadAsset("adv/scenario/" + girl.ChaName + "/" + Path.GetFileName(path), asset, typeof(ScenarioData), (string)null);
				if (val != null)
				{
					ScenarioData asset2 = val.GetAsset<ScenarioData>();
					if (!((Object)(object)asset2 == (Object)null) && asset2.list != null && asset2.list.Count != 0)
					{
						return asset2.list;
					}
				}
			}
			return null;
		}

		public static void Touch(this TalkScene talkScene, TouchLocation touchLocation, TouchKind touchKind, Vector3 touchPosition = default(Vector3))
		{
			//IL_001c: Unknown result type (might be due to invalid IL or missing references)
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			int touchMode = talkScene.m_touchMode;
			talkScene.m_touchMode = (int)touchKind;
			talkScene.TouchFunc(touchLocation.ToString(), touchPosition);
			talkScene.m_touchMode = touchMode;
		}
	}
	internal sealed class TestGameFunctionController : GameCustomFunctionController
	{
		protected internal override void OnEndH(MonoBehaviour proc, HFlag hFlag, bool vr)
		{
			KoikatuAPI.Logger.Log((LogLevel)12, (object)$"GameController - OnEndH - proc={proc} HFlag={hFlag} vr={vr}");
		}

		protected internal override void OnEnterHotelMyroomMenu()
		{
			KoikatuAPI.Logger.Log((LogLevel)12, (object)"GameController - OnEnterHotelMyroomMenu");
		}

		protected internal override void OnGameLoad(GameSaveLoadEventArgs args)
		{
			KoikatuAPI.Logger.Log((LogLevel)12, (object)("GameController - OnGameLoad - Path=" + args.FullFilename));
		}

		protected internal override void OnGameSave(GameSaveLoadEventArgs args)
		{
			KoikatuAPI.Logger.Log((LogLevel)12, (object)("GameController - OnGameSave - Path=" + args.FullFilename));
		}

		protected internal override void OnStartH(MonoBehaviour proc, HFlag hFlag, bool vr)
		{
			KoikatuAPI.Logger.Log((LogLevel)12, (object)$"GameController - OnStartH - proc={proc} HFlag={hFlag} vr={vr}");
		}

		protected internal unsafe override void OnDayChange(Week day)
		{
			KoikatuAPI.Logger.Log((LogLevel)12, (object)("GameController - OnDayChange - day=" + ((object)(*(Week*)(&day))/*cast due to .constrained prefix*/).ToString()));
		}

		protected internal unsafe override void OnPeriodChange(Type period)
		{
			KoikatuAPI.Logger.Log((LogLevel)12, (object)("GameController - OnPeriodChange - period=" + ((object)(*(Type*)(&period))/*cast due to .constrained prefix*/).ToString()));
		}

		protected internal override void OnNewGame()
		{
			KoikatuAPI.Logger.Log((LogLevel)12, (object)"GameController - OnNewGame");
		}
	}
	internal static class CustomTalkSceneTouchIcon
	{
		private sealed class TouchIconEntry
		{
			public readonly Sprite Icon;

			public readonly int Row;

			public readonly int Order;

			public readonly Action<Button> OnCreated;

			internal Object Instance;

			public TouchIconEntry(Sprite icon, Action<Button> onCreated, int row, int order)
			{
				Icon = icon;
				OnCreated = onCreated;
				Row = row;
				Order = order;
			}

			public void Dispose()
			{
				Object.Destroy(Instance);
			}
		}

		private static readonly List<TouchIconEntry> _buttons = new List<TouchIconEntry>();

		public static IDisposable AddTouchIcon(Sprite icon, Action<Button> onCreated, int row = 1, int order = 0)
		{
			if ((Object)(object)icon == (Object)null)
			{
				throw new ArgumentNullException("icon");
			}
			if (onCreated == null)
			{
				throw new ArgumentNullException("onCreated");
			}
			if (row < 0 || row > 5)
			{
				throw new ArgumentOutOfRangeException("row", "row should be either 0, 1 or 2. It can't be below 0 or higher than 5");
			}
			Object.DontDestroyOnLoad((Object)(object)icon);
			TouchIconEntry entry = new TouchIconEntry(icon, onCreated, row, order);
			_buttons.Add(entry);
			return Disposable.Create((Action)delegate
			{
				_buttons.Remove(entry);
				entry.Dispose();
			});
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(TalkScene), "Setup")]
		private static void AwakePost(TalkScene __instance)
		{
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0023: Unknown result type (might be due to invalid IL or missing references)
			//IL_0028: Unknown result type (might be due to invalid IL or missing references)
			//IL_009b: Unknown result type (might be due to invalid IL or missing references)
			//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
			//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
			//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
			//IL_012f: Unknown result type (might be due to invalid IL or missing references)
			//IL_013c: Unknown result type (might be due to invalid IL or missing references)
			//IL_0141: Unknown result type (might be due to invalid IL or missing references)
			//IL_0152: Unknown result type (might be due to invalid IL or missing references)
			//IL_0157: Unknown result type (might be due to invalid IL or missing references)
			Transform transform = ((Component)__instance.buttonTouch[0]).transform;
			Transform transform2 = ((Component)__instance.buttonTouch[1]).transform;
			float x = (transform.localPosition - transform2.localPosition).x;
			foreach (IGrouping<int, TouchIconEntry> item in from touchIconEntry in _buttons
				group touchIconEntry by touchIconEntry.Row)
			{
				float num = 0f - x;
				if (item.Key == 0)
				{
					num += 2f * x;
				}
				float num2 = x * (float)item.Key * 0.97f;
				Vector3 val = transform2.localPosition + new Vector3(num, num2, 0f);
				foreach (TouchIconEntry item2 in item.OrderBy((TouchIconEntry touchIconEntry) => touchIconEntry.Order).ThenBy((TouchIconEntry item) => _buttons.IndexOf(item)))
				{
					GameObject val2 = Object.Instantiate<GameObject>(((Component)transform).gameObject, transform.parent, false);
					val2.transform.localPosition = val + new Vector3(x, 0f, 0f);
					val = val2.transform.localPosition;
					Button component = val2.GetComponent<Button>();
					((UnityEventBase)(object)component.onClick).ActuallyRemoveAllListeners();
					((Selectable)component).image.sprite = item2.Icon;
					((Selectable)component).transition = (Transition)1;
					item2.Instance = (Object)(object)val2;
					item2.OnCreated(component);
				}
			}
		}

		[HarmonyPostfix]
		[HarmonyPatch(typeof(TalkScene), "Cancel")]
		private static void CancelPost()
		{
			foreach (TouchIconEntry button in _buttons)
			{
				button.Dispose();
			}
		}
	}
	/// <summary>
	/// Utilities for creating and playing custom ADV scenes (talking scenes with the text box at the bottom).
	/// Check CommandList.CommandGet in dnSpy to see source for different ADV commands that you can use.
	/// You can use the ADV_Editor plugin to help with creating custom events: https://github.com/ManlyMarco/ADV_Editor
	/// <code>
	/// var list = EventUtils.CreateNewEvent();
	/// list.Add(Program.Transfer.Text(EventUtils.HeroineName, "Hi, what's your hobby?"));
	/// list.Add(Program.Transfer.Text(EventUtils.PlayerName, "I make plugins for KK!"));
	/// list.Add(Program.Transfer.Text(EventUtils.HeroineName, "That got me wet, take me now!"));
	/// list.Add(Program.Transfer.Text(EventUtils.PlayerName, "No time, writing code."));
	/// list.Add(Program.Transfer.Close());
	/// return EventUtils.StartTextSceneEvent(talkScene, list, decreaseTalkTime: true);
	/// </code>
	/// </summary>
	public static class EventApi
	{
		/// <summary>
		/// Use as Text owner to get the neutral white text used to describe the situation
		/// </summary>
		public const string Narrator = "";

		/// <summary>
		/// Returns empty on default character. Not sure what's the intended use, could be used to set text to player's color while not having player name appear
		/// Need to do Program.SetParam and/or Command.CharaChange on player/heroine for this to work
		/// </summary>
		public const string Player = "[P]";

		/// <summary>
		/// Returns empty on default character. Avoid using, better to use PlayerFullName
		/// Need to do Program.SetParam and/or Command.CharaChange on player/heroine for this to work
		/// </summary>
		public const string PlayerSurname = "[P姓]";

		/// <summary>
		/// Should be used when indicating who is speaking
		/// Need to do Program.SetParam and/or Command.CharaChange on player/heroine for this to work
		/// </summary>
		public const string PlayerName = "[P名]";

		/// <summary>
		/// Name + Surname. Returns same as PlayerName on default character since he has no surname
		/// Need to do Program.SetParam and/or Command.CharaChange on player/heroine for this to work
		/// </summary>
		public const string PlayerFullName = "[P名前]";

		/// <summary>
		/// Nickname. Doesn't seem to work, not set with Program.SetParam?
		/// </summary>
		public const string PlayerNickname = "[Pあだ名]";

		/// <summary>
		/// Avoid using, not sure what's the use
		/// Need to do Program.SetParam and/or Command.CharaChange on player/heroine for this to work
		/// </summary>
		public const string Heroine = "[H]";

		/// <summary>
		/// Some characters might not have a surname, safer to use HeroineFullName
		/// Need to do Program.SetParam and/or Command.CharaChange on player/heroine for this to work
		/// </summary>
		public const string HeroineSurname = "[H姓]";

		/// <summary>
		/// Should be used when indicating who is speaking
		/// Need to do Program.SetParam and/or Command.CharaChange on player/heroine for this to work
		/// </summary>
		public const string HeroineName = "[H名]";

		/// <summary>
		/// Name + Surname
		/// Need to do Program.SetParam and/or Command.CharaChange on player/heroine for this to work
		/// </summary>
		public const string HeroineFullName = "[H名前]";

		/// <summary>
		/// Nickname. Doesn't seem to work, not set with Program.SetParam?
		/// </summary>
		public const string HeroineNickname = "[Hあだ名]";

		/// <summary>
		/// Get current save data of the player
		/// </summary>
		public static Player GetPlayerData()
		{
			WorldData saveData = Game.saveData;
			if (saveData == null)
			{
				return null;
			}
			return saveData.player;
		}

		/// <summary>
		/// Helper for creating a new event command list. Sets up player variables automatically.
		/// </summary>
		/// <param name="waitForSceneFade">Stop processing inputs until any Scene.Fade finishes (<see cref="F:ADV.Command.SceneFadeRegulate" />, <see cref="F:ADV.Command.SceneFade" />). If true, game might lock up in some cases.</param>
		/// <param name="setPlayerParam">Automatically add any vars of the player to the start of the list (Program.SetParam). You still need to add any Heroine params either through code or by selecting the character with the <see cref="F:ADV.Command.CharaChange" /> command.</param>
		public static List<Transfer> CreateNewEvent(bool waitForSceneFade = false, bool setPlayerParam = true)
		{
			List<Transfer> list = Transfer.NewList(true, waitForSceneFade);
			if (setPlayerParam)
			{
				Player playerData = GetPlayerData();
				if (playerData == null)
				{
					throw new ArgumentNullException("playerData");
				}
				Program.SetParam((CharaData)(object)playerData, list);
			}
			return list;
		}

		public static IEnumerator StartTextSceneEvent(TalkScene talkScene, IEnumerable<Transfer> commands, bool decreaseTalkTime, bool endTalkScene = false)
		{
			if (commands == null)
			{
				throw new ArgumentNullException("commands");
			}
			if ((Object)(object)talkScene == (Object)null || !talkScene.isActive)
			{
				throw new ArgumentNullException("talkScene", "Has to be ran inside of a TalkScene");
			}
			if (talkScene.targetHeroine == null)
			{
				throw new ArgumentNullException("targetHeroine", "Heroine in TalkScene is null somehow?");
			}
			CancellationToken token = talkScene.cancellation.Token;
			token.ThrowIfCancellationRequested();
			List<Transfer> list = commands.ToList();
			list.Insert(0, Transfer.Create(true, (Command)186, new string[2] { "-2", "true" }));
			((Behaviour)talkScene.canvas).enabled = false;
			talkScene.raycast.enabled = false;
			yield return UniTaskExtensions.ToCoroutine(talkScene.StartADV(list, token), (Action<Exception>)Debug.LogException);
			if (decreaseTalkTime)
			{
				Singleton<GameAssist>.Instance.DecreaseTalkTime(talkScene.targetHeroine, 1);
				if (talkScene.targetHeroine.talkTime <= 0)
				{
					endTalkScene = true;
				}
			}
			if (endTalkScene)
			{
				yield return UniTaskExtensions.ToCoroutine(talkScene.TalkEnd(token), (Action<Exception>)Debug.LogException);
			}
			talkScene.LeaveAloneCancel();
			talkScene.lstColDisposable.ForEach(delegate(ColDisposableInfo x)
			{
				x.End();
			});
			talkScene.TouchCancel();
			if ((Object)(object)talkScene.transVoice != (Object)null)
			{
				Voice.Stop(talkScene.transVoice);
				talkScene.transVoice = null;
			}
			if (!token.IsCancellationRequested)
			{
				talkScene.OnClickMain(-1);
			}
			if (!endTalkScene)
			{
				yield return UniTaskExtensions.ToCoroutine(talkScene.CommandWait(token), (Action<Exception>)Debug.LogException);
			}
		}

		public static IEnumerator StartAdvEvent(IEnumerable<Transfer> commands, Vector3 position, Quaternion rotation, bool fadeIn = true, OpenDataProc extraData = null, CameraData camera = null, List<Heroine> heroines = null)
		{
			//IL_000e: Unknown result type (might be due to invalid IL or missing references)
			//IL_000f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			if (commands == null)
			{
				throw new ArgumentNullException("commands");
			}
			List<Transfer> list = commands.ToList();
			if (list.All((Transfer x) => (int)x.param.Command != 24))
			{
				list.Add(Transfer.Close());
				Debug.LogWarning((object)"No Close command in the transfer list! Adding close at end to prevent lockup. Add Program.Transfer.Close() at the end of list to fix this.");
			}
			CancellationToken token = CancellationToken.None;
			ActionScene actScene = SingletonInitializer<ActionScene>.instance;
			actScene.Player.isActionNow = true;
			string prevBGM = string.Empty;
			float prevVolume = 1f;
			yield return TuplelessGetBgmAndVolume(delegate(string x, float y)
			{
				prevBGM = x;
				prevVolume = y;
			});
			if (fadeIn)
			{
				if (list.Take(4).All((Transfer x) => (int)x.param.Command != 63))
				{
					list.Insert(0, Transfer.Create(true, (Command)63, new string[1] { "false" }));
					Debug.LogWarning((object)"No 'SceneFadeRegulate false' command at the start of the transfer list when fadeIn=true! Adding SceneFadeRegulate at start to prevent lockup. Add 'SceneFadeRegulate false' at the start of list to fix this.");
				}
				if (list.All((Transfer x) => (int)x.param.Command != 62 || !(x.param.Args.FirstOrDefault()?.ToLower() == "out")))
				{
					list.Insert(1, Transfer.Create(true, (Command)62, new string[1] { "out" }));
					Debug.LogWarning((object)"No 'SceneFade out' command in the transfer list! Adding 'SceneFade out' at start to prevent lockup. Add 'SceneFade out' after you are done with initializing the scene and before first text to fix this. Make sure it's set to multi=true and that there are no multi=false items before it or the game will lock up.");
				}
				if (list.All((Transfer x) => (int)x.param.Command != 62 || !(x.param.Args.FirstOrDefault()?.ToLower() == "in")))
				{
					Debug.LogWarning((object)"No 'SceneFade in' command in the transfer list! The scene won't fade out back to gameplay, instead it will instantly jump at the end until you add a 'SceneFade in' command before the Close command. Warning: Make sure that 'SceneFadeRegulate false' command has been ran before you run SceneFade or it will lock up.");
				}
				yield return UniTaskExtensions.ToCoroutine(((FadeCanvas)Scene.sceneFadeCanvas).StartFadeAysnc((Fade)1, false), (Action<Exception>)Debug.LogException);
			}
			list.Insert(1, Transfer.Create(true, (Command)105, new string[1] { Program.BASE_FOV }));
			((Base)actScene.Player).SetActive(false);
			actScene.npcList.ForEach(delegate(NPC p)
			{
				((Base)p).SetActive(false);
			});
			actScene.npcList.ForEach(delegate(NPC p)
			{
				p.Pause(true);
			});
			if ((Object)(object)actScene.fixChara != (Object)null)
			{
				((Base)actScene.fixChara).SetActive(false);
			}
			bool isOpenADV = false;
			if (extraData == null)
			{
				extraData = new OpenDataProc();
			}
			OpenDataProc obj = extraData;
			obj.onLoad = (Action)Delegate.Combine(obj.onLoad, (Action)delegate
			{
				isOpenADV = true;
			});
			yield return UniTaskExtensions.ToCoroutine(Program.Open(new Data
			{
				fadeInTime = 0f,
				position = position,
				rotation = rotation,
				camera = camera,
				heroineList = (heroines ?? actScene.AdvScene.Scenario.heroineList),
				scene = (MonoBehaviour)(object)SingletonInitializer<ActionScene>.instance,
				transferList = list
			}, token, extraData), (Action<Exception>)Debug.LogException);
			yield return UniTaskExtensions.ToCoroutine(UniTask.WaitUntil((Func<bool>)(() => isOpenADV), (PlayerLoopTiming)8, token), (Action<Exception>)Debug.LogException);
			yield return UniTaskExtensions.ToCoroutine(Program.Wait(string.Empty, token), (Action<Exception>)Debug.LogException);
			((Base)actScene.Player).SetActive(true);
			actScene.npcList.ForEach(delegate(NPC p)
			{
				((Base)p).SetActive(((Base)p).mapNo == ((BaseMap)actScene.Map).no);
			});
			actScene.npcList.ForEach(delegate(NPC p)
			{
				p.Pause(false);
			});
			if ((Object)(object)actScene.fixChara != (Object)null)
			{
				((Base)actScene.fixChara).SetActive(((Base)actScene.fixChara).mapNo == ((BaseMap)actScene.Map).no);
			}
			yield return UniTaskExtensions.ToCoroutine(((FadeCanvas)Scene.sceneFadeCanvas).StartFadeAysnc((Fade)2, false), (Action<Exception>)Debug.LogException);
			Scene.sceneFadeCanvas.DefaultColor();
			yield return UniTaskExtensions.ToCoroutine(Sound.GetFadePlayerWhileNull(prevBGM, prevVolume), (Action<Exception>)Debug.LogException);
			actScene.Player.isActionNow = false;
		}

		/// <summary>
		/// Start a new "light" ADV scene that only pauses player input and shows a dialog box. Can be used in roaming mode and some other cases.
		/// Best to use this for events where player thinks or talks to himself with no other characters participating, for example after picking up an item on the map.
		/// Do not use in TalkScenes, use <see cref="M:KKAPI.MainGame.EventApi.StartTextSceneEvent(TalkScene,System.Collections.Generic.IEnumerable{ADV.Program.Transfer},System.Boolean,System.Boolean)" /> instead.
		/// You can get variables set in the commands through actScene.AdvScene.Scenario.Vars
		/// You need to use Program.SetParam if you want to add parameters related to a heroine. Alternatively use the CharaChange command with the global heroine syntax.
		/// Warning: You have to have a Close command or the scene will softlock after reaching the end!
		/// </summary>
		/// <param name="commands">List of commands for the event</param>
		public static IEnumerator StartMonologueEvent(IEnumerable<Transfer> commands)
		{
			if (commands == null)
			{
				throw new ArgumentNullException("commands");
			}
			List<Transfer> list = commands.ToList();
			if (list.All((Transfer x) => (int)x.param.Command != 24))
			{
				list.Add(Transfer.Close());
				Debug.LogWarning((object)"No Close command in the transfer list! Adding close at end to prevent lockup. Add Program.Transfer.Close() at the end of list to fix this.");
			}
			CancellationToken token = CancellationToken.None;
			ActionScene actScene = SingletonInitializer<ActionScene>.instance;
			actScene.Player.isActionNow = true;
			string prevBGM = string.Empty;
			float prevVolume = 1f;
			yield return TuplelessGetBgmAndVolume(delegate(string x, float y)
			{
				prevBGM = x;
				prevVolume = y;
			});
			ActionScene instance = SingletonInitializer<ActionScene>.instance;
			Transform transform = ((Component)Camera.main).transform;
			bool isOpenADV = false;
			yield return UniTaskExtensions.ToCoroutine(Program.Open(new Data
			{
				position = ((Base)instance.Player).position,
				rotation = ((Base)instance.Player).rotation,
				scene = (MonoBehaviour)(object)instance,
				camera = new CameraData
				{
					position = transform.position,
					rotation = transform.rotation
				},
				transferList = list
			}, token, new OpenDataProc
			{
				onLoad = delegate
				{
					isOpenADV = true;
				}
			}), (Action<Exception>)Debug.LogException);
			yield return UniTaskExtensions.ToCoroutine(UniTask.WaitUntil((Func<bool>)(() => isOpenADV), (PlayerLoopTiming)8, token), (Action<Exception>)Debug.LogException);
			yield return UniTaskExtensions.ToCoroutine(Program.ADVProcessingCheck(token), (Action<Exception>)Debug.LogException);
			yield return UniTaskExtensions.ToCoroutine(Sound.GetFadePlayerWhileNull(prevBGM, prevVolume), (Action<Exception>)Debug.LogException);
			Scene.sceneFadeCanvas.DefaultColor();
			actScene.Player.isActionNow = false;
		}

		private static IEnumerator TuplelessGetBgmAndVolume(Action<string, float> callback)
		{
			Sound_Component currentBgm = Sound.GetBGM();
			if ((Object)(object)currentBgm != (Object)null)
			{
				AudioSource src = ((Component)currentBgm).GetComponent<AudioSource>();
				FadePlayer fp = ((Component)src).GetComponent<FadePlayer>();
				yield return (object)new WaitWhile((Func<bool>)(() => (Object)(object)fp != (Object)null && !(fp.nowState is Playing)));
				callback(currentBgm.bundle, src.volume);
			}
			else
			{
				callback(string.Empty, 1f);
			}
		}

		/// <summary>
		/// Reads value of a variable from the ADV VAR dictionary.
		/// </summary>
		/// <typeparam name="T">Type of the value.</typeparam>
		/// <param name="advvars">The VAR dictionary.</param>
		/// <param name="varName">Name of the variable to get.</param>
		/// <param name="value">Value of the variable if it exists and is of a type equal to or convertible to <typeparamref name="T" />. If the variable isn't defined or is null, a default value is returned.</param>
		/// <returns>True if the value exists and its value could be read, false otherwise.</returns>
		public static bool TryGetVarValue<T>(this Dictionary<string, ValData> advvars, string varName, out T value) where T : IConvertible
		{
			if (advvars == null)
			{
				throw new ArgumentNullException("advvars");
			}
			if (varName == null)
			{
				throw new ArgumentNullException("varName");
			}
			if (advvars.TryGetValue(varName, out var value2))
			{
				if (value2.o == null)
				{
					value = default(T);
					return true;
				}
				if (value2.o is T val)
				{
					value = val;
					return true;
				}
				try
				{
					value = (T)Convert.ChangeType(value2.o, typeof(T));
					return true;
				}
				catch (Exception ex)
				{
					Debug.Log((object)("Could not convert VAR name=" + varName + " from type=" + value2.o.GetType().Name + " to type=" + typeof(T).Name + " - " + ex.Message));
				}
			}
			value = default(T);
			return false;
		}
	}
	/// <summary>
	/// Extensions useful in the main game
	/// </summary>
	public static class GameExtensions
	{
		public static bool IsShowerPeeping(this HFlag hFlag)
		{
			//IL_0015: Unknown result type (might be due to invalid IL or missing references)
			//IL_001b: Invalid comparison between Unknown and I4
			if ((Object)(object)hFlag == (Object)null)
			{
				throw new ArgumentNullException("hFlag");
			}
			if ((int)hFlag.mode == 4)
			{
				return hFlag.nowAnimationInfo.nameAnimation == "シャワー覗き";
			}
			return false;
		}

		public static Heroine GetHeroine(this ChaControl chaControl)
		{
			if ((Object)(object)chaControl == (Object)null)
			{
				throw new ArgumentNullException("chaControl");
			}
			if (!SingletonInitializer<Game>.initialized)
			{
				return null;
			}
			return Game.HeroineList.Find((Heroine heroine) => (Object)(object)((CharaData)heroine).chaCtrl == (Object)(object)chaControl);
		}

		public static Heroine GetHeroine(this ChaFileControl chaFile)
		{
			if (chaFile == null)
			{
				throw new ArgumentNullException("chaFile");
			}
			if (!SingletonInitializer<Game>.initialized)
			{
				return null;
			}
			return Game.HeroineList.Find((Heroine heroine) => heroine.GetRelatedChaFiles().Contains(chaFile));
		}

		/// <summary>
		/// Get the NPC that represents this heroine in the game. Works only in the main game.
		/// If the heroine has not been spawned into the game it returns null.
		/// </summary>
		public static NPC GetNPC(this Heroine heroine)
		{
			if (heroine == null)
			{
				throw new ArgumentNullException("heroine");
			}
			Base charaBase = ((CharaData)heroine).charaBase;
			NPC val = (NPC)(object)((charaBase is NPC) ? charaBase : null);
			if (val != null)
			{
				return val;
			}
			if ((Object)(object)((CharaData)heroine).transform == (Object)null)
			{
				return null;
			}
			return ((Component)((CharaData)heroine).transform).GetComponent<NPC>();
		}

		/// <summary>
		/// Get ChaFiles that are related to this heroine. Warning: It might not return some copies.
		/// </summary>
		public static IEnumerable<ChaFileControl> GetRelatedChaFiles(this Heroine heroine)
		{
			if (heroine == null)
			{
				throw new ArgumentNullException("heroine");
			}
			HashSet<ChaFileControl> hashSet = new HashSet<ChaFileControl>();
			if (((CharaData)heroine).charFile != null)
			{
				hashSet.Add(((CharaData)heroine).charFile);
			}
			if ((Object)(object)((CharaData)heroine).chaCtrl != (Object)null && ((ChaInfo)((CharaData)heroine).chaCtrl).chaFile != null)
			{
				hashSet.Add(((ChaInfo)((CharaData)heroine).chaCtrl).chaFile);
			}
			NPC nPC = heroine.GetNPC();
			if ((Object)(object)nPC != (Object)null && (Object)(object)((Base)nPC).chaCtrl != (Object)null && ((ChaInfo)((Base)nPC).chaCtrl).chaFile != null)
			{
				hashSet.Add(((ChaInfo)((Base)nPC).chaCtrl).chaFile);
			}
			return hashSet;
		}

		public static Player GetPlayer(this ChaControl chaControl)
		{
			if ((Object)(object)chaControl == (Object)null)
			{
				throw new ArgumentNullException("chaControl");
			}
			if (!SingletonInitializer<Game>.initialized || Game.Player == null)
			{
				return null;
			}
			if (!((Object)(object)((CharaData)Game.Player).chaCtrl == (Object)(object)chaControl))
			{
				return null;
			}
			return Game.Player;
		}

		public static Player GetPlayer(this ChaFileControl chaFile)
		{
			if (chaFile == null)
			{
				throw new ArgumentNullException("chaFile");
			}
			if (!SingletonInitializer<Game>.initialized || Game.Player == null)
			{
				return null;
			}
			if (!Game.Player.GetRelatedChaFiles().Contains(chaFile))
			{
				return null;
			}
			return Game.Player;
		}

		/// <summary>
		/// Get ChaFiles that are related to this player. Warning: It might not return some copies.
		/// </summary>
		public static IEnumerable<ChaFileControl> GetRelatedChaFiles(this Player player)
		{
			if (player == null)
			{
				throw new ArgumentNullException("player");
			}
			HashSet<ChaFileControl> hashSet = new HashSet<ChaFileControl>();
			if (((CharaData)player).charFile != null)
			{
				hashSet.Add(((CharaData)player).charFile);
			}
			if ((Object)(object)((CharaData)player).chaCtrl != (Object)null && ((ChaInfo)((CharaData)player).chaCtrl).chaFile != null)
			{
				hashSet.Add(((ChaInfo)((CharaData)player).chaCtrl).chaFile);
			}
			return hashSet;
		}

		public static void SetIsCursorLock(this ActionScene actScene, bool value)
		{
			actScene._isCursorLock = value;
		}

		/// <summary>
		/// Get a list of free slots in class roster. New heroines can be added to these slots in saveData.heroineList.
		/// Warning: When inside the character roster, ClassRoomSelectScene.instance._classRoomList.charaList has to be used instead!
		/// <example>
		/// var freeSlot = saveData.GetFreeClassSlots(1).FirstOrDefault();
		/// freeSlot.SetCharFile(fairyCard.charFile);
		/// freeSlot.charFileInitialized = true;
		/// saveData.heroineList.Add(freeSlot);
		/// </example>
		/// </summary>
		/// <param name="saveData"></param>
		/// <param name="classNumber">Class to search for free slots. Starts at 0, 1 is player's class, last 'class' is not usable since it's only for NPCs.</param>
		public static IEnumerable<Heroine> GetFreeClassSlots(this WorldData saveData, int classNumber)
		{
			return (from index in Enumerable.Range(0, saveData.GetClassMaxSeatCount(classNumber))
				where saveData.GetHeroineAtSeat(classNumber, index) == null
				select index).Select((Func<int, Heroine>)((int index) => new Heroine(true)
			{
				schoolClass = classNumber,
				schoolClassIndex = index
			}));
		}

		/// <summary>
		/// Get seat count in a class based on game settings.
		/// </summary>
		public static int GetClassMaxSeatCount(this WorldData saveData, int classNumber)
		{
			if (!saveData.isLiveNumMax)
			{
				switch (classNumber)
				{
				case 0:
					return 20;
				case 1:
					return 5;
				case 2:
					return 15;
				}
			}
			else
			{
				switch (classNumber)
				{
				case 0:
					return 45;
				case 1:
					return 20;
				case 2:
					return 35;
				}
			}
			return 0;
		}

		/// <summary>
		/// Get heroine at a specified class and seat.
		/// </summary>
		public static Heroine GetHeroineAtSeat(this WorldData saveData, int classNumber, int classIndex)
		{
			List<Heroine> list = (SingletonInitializer<ClassRoomSelectScene>.initialized ? SingletonInitializer<ClassRoomSelectScene>.instance._classRoomList.charaList.OfType<Heroine>().ToList() : saveData.heroineList);
			return list.Find((Heroine h) => ((CharaData)h).schoolClass == classNumber && ((CharaData)h).schoolClassIndex == classIndex);
		}
	}
	/// <summary>
	/// An equality comparer that uses StringComparison.OrdinalIgnoreCase rule
	/// </summary>
	public class IgnoreCaseEqualityComparer : IEqualityComparer<string>
	{
		/// <summary>
		/// Instance of the comparer for use in linq and such
		/// </summary>
		public static readonly IgnoreCaseEqualityComparer Instance = new IgnoreCaseEqualityComparer();

		/// <inheritdoc />
		public bool Equals(string x, string y)
		{
			if (x == null || y == null)
			{
				return false;
			}
			return x.Equals(y, StringComparison.OrdinalIgnoreCase);
		}

		/// <inheritdoc />
		public int GetHashCode(string obj)
		{
			return obj.GetHashCode();
		}
	}
}
