using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_ANDROID && !UNITY_EDITOR
using Unity.Notifications.Android;
#endif

namespace FarmGame.Services
{
    public struct FarmNotification
    {
        public int id;
        public string title;
        public string body;
        public DateTime fireAtUtc;
    }

    /// <summary>
    /// Powiadomienia systemowe. Gra planuje je w chwili zamknięcia/zminimalizowania
    /// (OnApplicationPause) i kasuje po powrocie - wtedy pokazuje komunikaty w samej grze.
    /// </summary>
    public interface INotificationService
    {
        IEnumerator Initialize();
        void ScheduleAll(IReadOnlyList<FarmNotification> list);
        void CancelAll();
        IReadOnlyList<FarmNotification> LastScheduled { get; }
    }

    public static class NotificationServiceFactory
    {
        public static INotificationService Create()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            return new AndroidNotificationService();
#else
            return new EditorNotificationService();
#endif
        }
    }

    /// <summary>W edytorze / na PC: nic nie wysyła, tylko loguje - pozwala testować bez telefonu.</summary>
    public class EditorNotificationService : INotificationService
    {
        readonly List<FarmNotification> last = new List<FarmNotification>();
        public IReadOnlyList<FarmNotification> LastScheduled => last;

        public IEnumerator Initialize() { yield break; }

        public void ScheduleAll(IReadOnlyList<FarmNotification> list)
        {
            last.Clear();
            last.AddRange(list);
            foreach (var n in list)
                Debug.Log($"[Powiadomienie] {n.fireAtUtc.ToLocalTime():HH:mm:ss} | {n.title}: {n.body}");
        }

        public void CancelAll() { }
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    public class AndroidNotificationService : INotificationService
    {
        const string ChannelId = "farm_channel";
        readonly List<FarmNotification> last = new List<FarmNotification>();
        public IReadOnlyList<FarmNotification> LastScheduled => last;

        public IEnumerator Initialize()
        {
            AndroidNotificationCenter.RegisterNotificationChannel(new AndroidNotificationChannel
            {
                Id = ChannelId,
                Name = "Farma",
                Importance = Importance.Default,
                Description = "Rośliny gotowe do zbioru i przypomnienia o podlewaniu",
            });

            // Android 13+ wymaga zgody użytkownika na powiadomienia.
            var request = new PermissionRequest();
            while (request.Status == PermissionStatus.RequestPending) yield return null;
        }

        public void ScheduleAll(IReadOnlyList<FarmNotification> list)
        {
            CancelAll();
            last.Clear();
            last.AddRange(list);
            foreach (var n in list)
            {
                var notification = new AndroidNotification
                {
                    Title = n.title,
                    Text = n.body,
                    FireTime = n.fireAtUtc.ToLocalTime(),
                };
                AndroidNotificationCenter.SendNotificationWithExplicitID(notification, ChannelId, n.id);
            }
        }

        public void CancelAll()
        {
            AndroidNotificationCenter.CancelAllScheduledNotifications();
            AndroidNotificationCenter.CancelAllDisplayedNotifications();
        }
    }
#endif
}
