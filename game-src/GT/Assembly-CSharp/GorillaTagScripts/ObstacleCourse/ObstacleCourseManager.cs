using System;
using System.Collections.Generic;
using Photon.Pun;

namespace GorillaTagScripts.ObstacleCourse
{
	public class ObstacleCourseManager : NetworkComponent, ITickSystemTick
	{
		public static ObstacleCourseManager Instance { get; private set; }

		public bool TickRunning { get; set; }

		protected override void Awake()
		{
			base.Awake();
			ObstacleCourseManager.Instance = this;
		}

		internal override void OnEnable()
		{
			base.OnEnable();
			TickSystem<object>.AddCallbackTarget(this);
		}

		internal override void OnDisable()
		{
			base.OnEnable();
			TickSystem<object>.RemoveCallbackTarget(this);
		}

		public void Tick()
		{
			foreach (ObstacleCourse obstacleCourse in this.allObstaclesCourses)
			{
				obstacleCourse.InvokeUpdate();
			}
		}

		private void OnDestroy()
		{
			this.allObstaclesCourses.Clear();
		}

		protected override void WriteDataPUN(PhotonStream stream, PhotonMessageInfo info)
		{
			if (info.Sender != PhotonNetwork.MasterClient)
			{
				return;
			}
			stream.SendNext(this.allObstaclesCourses.Count);
			for (int i = 0; i < this.allObstaclesCourses.Count; i++)
			{
				stream.SendNext(this.allObstaclesCourses[i].winnerActorNumber);
				stream.SendNext(this.allObstaclesCourses[i].currentState);
			}
		}

		protected override void ReadDataPUN(PhotonStream stream, PhotonMessageInfo info)
		{
			if (info.Sender != PhotonNetwork.MasterClient)
			{
				return;
			}
			int num = (int)stream.ReceiveNext();
			for (int i = 0; i < num; i++)
			{
				int num2 = (int)stream.ReceiveNext();
				ObstacleCourse.RaceState raceState = (ObstacleCourse.RaceState)stream.ReceiveNext();
				if (this.allObstaclesCourses[i].currentState != raceState)
				{
					this.allObstaclesCourses[i].Deserialize(num2, raceState);
				}
			}
		}

		public List<ObstacleCourse> allObstaclesCourses = new List<ObstacleCourse>();
	}
}
