// Host: embedded - owner group: EMBED (hosts/embedded, patcher/)
// Android only: compiled into the embedded DLL (MCVS_ANDROID), never into the net8 build. The member names are ThermalJni's
// (platform-independent, checked against android.jar by JniTableTests).
#if MCVS_ANDROID
using System;
using System.Globalization;
using Android.Runtime;
using McvsOffline.Embedded.Diagnostics;

namespace McvsOffline.Embedded.Android
{
    /// <summary>
    /// Build 34: the thermal status through raw JNI (the trimmed Mono.Android has no PowerManager binding; JNIEnv is complete):
    /// <c>Context.getSystemService("power")</c> once (kept as a global reference), then <c>PowerManager.getCurrentThermalStatus()</c>
    /// (API 29) and <c>getThermalHeadroom(int)</c> (API 30). Only <see cref="DeviceMonitor"/> calls it, on the watchdog thread:
    /// Java.Interop attaches that thread to the VM at its first JNI call (a thread-local <c>JniEnvironmentInfo</c>) and it stays
    /// attached for the life of the process (the watchdog never ends), so it is attached once. Every local reference is deleted
    /// (the thread never returns to Java, which would free them). Errors are thrown to the monitor, which says so once and stops.
    /// </summary>
    internal sealed class AndroidThermal : IThermalSource
    {
        private IntPtr powerManager;   // global reference
        private IntPtr powerManagerClass;   // global reference (keeps the method ids valid)
        private IntPtr statusId;
        private IntPtr headroomId;
        private int sdk;

        public string Name { get; private set; }

        public bool HasHeadroom
        {
            get { return headroomId != IntPtr.Zero; }
        }

        public string Open()
        {
            sdk = AndroidDiagnostics.SdkInt();
            if (sdk < ThermalJni.StatusMinSdk)
                return "PowerManager.getCurrentThermalStatus needs Android 10 (API " + ThermalJni.StatusMinSdk.ToString(CultureInfo.InvariantCulture) +
                       "); this phone has API " + sdk.ToString(CultureInfo.InvariantCulture);
            IntPtr context = global::Android.App.Application.Context.Handle;
            IntPtr contextClass = JNIEnv.GetObjectClass(context);
            IntPtr name = JNIEnv.NewString(ThermalJni.PowerService);
            try
            {
                IntPtr getSystemService = JNIEnv.GetMethodID(contextClass, "getSystemService", "(Ljava/lang/String;)Ljava/lang/Object;");
                IntPtr local = JNIEnv.CallObjectMethod(context, getSystemService, new JValue(name));
                if (local == IntPtr.Zero) return "Context.getSystemService(\"power\") returned null";
                powerManager = JNIEnv.NewGlobalRef(local);
                JNIEnv.DeleteLocalRef(local);
            }
            finally
            {
                JNIEnv.DeleteLocalRef(name);
                JNIEnv.DeleteLocalRef(contextClass);
            }
            powerManagerClass = JNIEnv.FindClass(ThermalJni.PowerManagerClass);   // a global reference
            statusId = JNIEnv.GetMethodID(powerManagerClass, ThermalJni.StatusMethod, ThermalJni.StatusDescriptor);
            if (statusId == IntPtr.Zero) return "PowerManager." + ThermalJni.StatusMethod + " not found";
            if (sdk >= ThermalJni.HeadroomMinSdk)
            {
                try
                {
                    headroomId = JNIEnv.GetMethodID(powerManagerClass, ThermalJni.HeadroomMethod, ThermalJni.HeadroomDescriptor);
                }
                catch (Exception)
                {
                    headroomId = IntPtr.Zero;
                }
            }
            Name = "PowerManager." + ThermalJni.StatusMethod + " (API " + sdk.ToString(CultureInfo.InvariantCulture) + ")";
            return null;
        }

        public int Status()
        {
            return JNIEnv.CallIntMethod(powerManager, statusId);
        }

        public float Headroom(int forecastSeconds)
        {
            if (headroomId == IntPtr.Zero) return DeviceSample.NoValue;
            return JNIEnv.CallFloatMethod(powerManager, headroomId, new JValue(forecastSeconds));
        }
    }
}
#endif
