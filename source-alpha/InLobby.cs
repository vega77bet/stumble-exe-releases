using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text;
using HarmonyLib;
using Il2Cpp;
using Il2CppLocalization;
using Il2CppStumble.TournamentsX;
using Il2CppTMPro;
using StumbleEXE.Extensions;
using StumbleEXE.Tools;
using UnityEngine;
using UnityEngine.UI;

namespace StumbleEXE.Modules;

public static class InLobby
{
	[HarmonyPatch(typeof(PlayViewController), "Start")]
	public static class StartPatch
	{
		[HarmonyPostfix]
		public static void Postfix()
		{
			string[] array = new string[2] { "PassButton", "NewBadge" };
			foreach (GameObject item in UnityEngine.Object.FindObjectsOfType<GameObject>())
			{
				string[] array2 = array;
				foreach (string text in array2)
				{
					if (item.name == text)
					{
						item.SetActive(value: false);
					}
				}
				if (item.name == "HeaderLobby")
				{
					Image component = item.GetComponent<Image>();
					if (component != null)
					{
						component.enabled = false;
					}
				}
			}
			GameObject gameObject = GameObject.Find("PartyButton");
			if (!(tournamentButton == null) || !(gameObject != null))
			{
				return;
			}
			tournamentButton = UnityEngine.Object.Instantiate(gameObject);
			tournamentButton.name = "TournamentButton";
			tournamentButton.transform.SetParent(gameObject.transform.parent, worldPositionStays: false);
			UnityEngine.Object.Destroy(tournamentButton.GetComponent<PartyButtonViewHelper>());
			UnityEngine.Object.Destroy(tournamentButton.GetComponentInChildren<TextMeshProLocator>());
			TextMeshProUGUI componentInChildren = tournamentButton.GetComponentInChildren<TextMeshProUGUI>();
			if (componentInChildren != null)
			{
				componentInChildren.text = Locator.GetTranslation("TOURNAMENTS");
				componentInChildren.fontSize = 14.5f;
				componentInChildren.enableWordWrapping = false;
				componentInChildren.fontSizeMin = 11f;
				componentInChildren.fontSizeMax = 14.5f;
				componentInChildren.enableAutoSizing = true;
				componentInChildren.alignment = TextAlignmentOptions.Center;
				componentInChildren.margin = new Vector4(0f, 0f, 0f, 0f);
				componentInChildren.rectTransform.anchorMin = new Vector2(0.025f, 0.025f);
				componentInChildren.rectTransform.anchorMax = new Vector2(0.975f, 0.3f);
				componentInChildren.rectTransform.pivot = new Vector2(0.5f, 0.5f);
				componentInChildren.rectTransform.offsetMin = new Vector2(0f, 0f);
				componentInChildren.rectTransform.offsetMax = new Vector2(0f, 0f);
				componentInChildren.rectTransform.localScale = new Vector3(1f, 1f, 1f);
			}
			Button component2 = tournamentButton.GetComponent<Button>();
			if (component2 != null)
			{
				component2.onClick = new Button.ButtonClickedEvent();
				component2.onClick.AddListener((Action)delegate
				{
					VisualManager.ChangeState("TOURNAMENT_LIST_VIEW");
				});
			}
			Transform transform = tournamentButton.transform.Find("Image");
			if (transform != null)
			{
				Image component3 = transform.GetComponent<Image>();
				if (component3 != null)
				{
					Sprite sprite = ResourcesManager.GetSprite("tournamentIcon.png");
					if (sprite != null)
					{
						component3.sprite = sprite;
						component3.preserveAspect = true;
						component3.rectTransform.anchorMin = new Vector2(0.12f, 0.32f);
						component3.rectTransform.anchorMax = new Vector2(0.88f, 1.07f);
						component3.rectTransform.pivot = new Vector2(0.5f, 0.5f);
						component3.rectTransform.offsetMin = new Vector2(0f, 0f);
						component3.rectTransform.offsetMax = new Vector2(0f, 0f);
						component3.rectTransform.localScale = new Vector3(1f, 1f, 1f);
					}
				}
			}
			RectTransform componentInChildren2 = UnityEngine.Object.FindObjectOfType<GUITournamentXHomeButtonViewController>().GetComponentInChildren<RectTransform>();
			if (componentInChildren2 != null)
			{
				componentInChildren2.anchoredPosition += new Vector2(0f, -110f);
			}
		}
	}

	[HarmonyPatch(typeof(PlayViewController), "OnEnable")]
	public static class OnEnablePatch
	{
		[CompilerGenerated]
		private sealed class _003CAnimateText_003Ed__1 : IEnumerator<object>, IDisposable, IEnumerator
		{
			private int _003C_003E1__state;

			private object _003C_003E2__current;

			public TextMeshProUGUI textComponent;

			private float z_0004;

			private WaitForSeconds z_0005;

			object IEnumerator<object>.Current
			{
				[DebuggerHidden]
				get
				{
					return _003C_003E2__current;
				}
			}

			object IEnumerator.Current
			{
				[DebuggerHidden]
				get
				{
					return _003C_003E2__current;
				}
			}

			[DebuggerHidden]
			public _003CAnimateText_003Ed__1(int _003C_003E1__state)
			{
				this._003C_003E1__state = _003C_003E1__state;
			}

			[DebuggerHidden]
			void IDisposable.Dispose()
			{
				z_0005 = null;
				_003C_003E1__state = -2;
			}

			private bool MoveNext()
			{
				int num = _003C_003E1__state;
				if (num != 0)
				{
					if (num != 1)
					{
						return false;
					}
					_003C_003E1__state = -1;
				}
				else
				{
					_003C_003E1__state = -1;
					if (textComponent == null)
					{
						return false;
					}
					z_0004 = 0f;
					z_0005 = new WaitForSeconds(0.75f);
				}
				z_0004 += 0.015f;
				if (z_0004 > 1f)
				{
					z_0004 -= 1f;
				}
				string text = "Stumble EXE (ALPHA)";
				StringBuilder stringBuilder = new StringBuilder();
				for (int i = 0; i < text.Length; i++)
				{
					float t = (Mathf.Sin(z_0004 * (float)Math.PI * 2f + (float)i * 0.2f) + 1f) / 2f;
					Color a = new Color(0.7019647f, 0.13725883f, 0.20784706f);
					Color b = new Color(0.39608234f, 0.043141175f, 0.08627843f);
					Color c = Color.Lerp(a, b, t);
					stringBuilder.Append($"<color=#{ColorToHex(c)}>{text[i]}</color>");
				}
				if (textComponent != null)
				{
					textComponent.text = stringBuilder.ToString();
				}
				_003C_003E2__current = z_0005;
				_003C_003E1__state = 1;
				return true;
			}

			bool IEnumerator.MoveNext()
			{
				//ILSpy generated this explicit interface implementation from .override directive in MoveNext
				return this.MoveNext();
			}

			[DebuggerHidden]
			void IEnumerator.Reset()
			{
				throw new NotSupportedException();
			}
		}

		[HarmonyPostfix]
		public static void Postfix()
		{
			GameObject.Find("PassButton")?.SetActive(value: false);
			GameObject gameObject = GameObject.Find("Environment");
			if (gameObject != null)
			{
				TextMeshProUGUI component = gameObject.GetComponent<TextMeshProUGUI>();
				if (component != null)
				{
					component.text = "<color=#881624>S</color><color=#811421>t</color><color=#79111E>u</color><color=#730F1C>m</color><color=#6E0E19>b</color><color=#690C18>l</color><color=#660B17>e</color><color=#650B16> </color><color=#650B16>E</color><color=#670C17>X</color><color=#6A0D18>E</color> <size=58%><color=#B9BDC4>(ALPHA)</color></size>";
				}
			}
		}

		[IteratorStateMachine(typeof(_003CAnimateText_003Ed__1))]
		public static IEnumerator AnimateText(TextMeshProUGUI textComponent)
		{
			//yield-return decompiler failed: Unexpected instruction in Iterator.Dispose()
			return new _003CAnimateText_003Ed__1(0)
			{
				textComponent = textComponent
			};
		}

		private static string ColorToHex(Color c)
		{
			int num = Mathf.Clamp((int)(c.r * 255f), 0, 255);
			int num2 = Mathf.Clamp((int)(c.g * 255f), 0, 255);
			int num3 = Mathf.Clamp((int)(c.b * 255f), 0, 255);
			return $"{num:X2}{num2:X2}{num3:X2}";
		}
	}

	public static bool IsAnimating;

	public static GameObject tournamentButton;
}
