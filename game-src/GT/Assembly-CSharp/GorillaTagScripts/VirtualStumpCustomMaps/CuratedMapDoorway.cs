using System;
using Modio.Mods;
using UnityEngine;
using UnityEngine.Events;

namespace GorillaTagScripts.VirtualStumpCustomMaps
{
	public class CuratedMapDoorway : MonoBehaviour
	{
		private Mod CuratedMod { get; set; }

		public bool HasCuratedMap
		{
			get
			{
				return this.CuratedMod != null;
			}
		}

		public void OnEnable()
		{
			CuratedDestinationsManager.OnCuratedMapsUpdated.AddListener(new UnityAction(this.OnCuratedMapsUpdated));
			if (CuratedDestinationsManager.HasRetrievedCuratedMaps)
			{
				this.OnCuratedMapsUpdated();
				return;
			}
			CuratedDestinationsManager.RetrieveCuratedMaps(false);
		}

		public void OnDisable()
		{
			CuratedDestinationsManager.OnCuratedMapsUpdated.RemoveListener(new UnityAction(this.OnCuratedMapsUpdated));
		}

		private void OnCuratedMapsUpdated()
		{
			Mod mod;
			CuratedDestinationsManager.TryGetCuratedMod(this.doorway, out mod);
			this.CuratedMod = mod;
			UnityEvent<Mod> unityEvent = this.onCuratedMapResolved;
			if (unityEvent == null)
			{
				return;
			}
			unityEvent.Invoke(mod);
		}

		[Tooltip("Which slot in the DestinationsCurated TitleData ID list this doorway loads")]
		[SerializeField]
		private CuratedDestinationsManager.CuratedDoorway doorway;

		public UnityEvent<Mod> onCuratedMapResolved;
	}
}
