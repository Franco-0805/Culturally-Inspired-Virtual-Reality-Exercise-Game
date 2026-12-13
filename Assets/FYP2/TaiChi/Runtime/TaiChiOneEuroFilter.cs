using UnityEngine;

namespace FYP2.TaiChi
{
    // Adaptive low-pass filter (Casiez, Roussel, Vogel — CHI 2012).
    // Strongly attenuates landmark jitter at rest while raising cutoff frequency
    // proportionally to speed so deliberate steps incur minimal lag.
    public sealed class OneEuroScalar
    {
        readonly float minCutoff, beta, dCutoff;
        float value, derivative;
        bool initialized;

        public OneEuroScalar(float minCutoff = 1.6f, float beta = 3.5f, float dCutoff = 1.0f)
        {
            this.minCutoff = Mathf.Max(.01f, minCutoff);
            this.beta = Mathf.Max(0f, beta);
            this.dCutoff = Mathf.Max(.01f, dCutoff);
        }

        public void Reset()
        {
            initialized = false;
            value = derivative = 0f;
        }

        public float Filter(float sample, float dt)
        {
            if (float.IsNaN(sample) || float.IsInfinity(sample)) return initialized ? value : 0f;
            if (!initialized || dt <= 1e-5f || float.IsNaN(dt) || float.IsInfinity(dt))
            {
                initialized = true;
                value = sample;
                derivative = 0f;
                return value;
            }

            float rawDerivative = (sample - value) / dt;
            float aD = Alpha(dCutoff, dt);
            derivative += aD * (rawDerivative - derivative);
            float cutoff = minCutoff + beta * Mathf.Abs(derivative);
            float a = Alpha(cutoff, dt);
            value += a * (sample - value);
            return value;
        }

        internal static float Alpha(float cutoff, float dt)
        {
            float tau = 1f / (2f * Mathf.PI * Mathf.Max(.01f, cutoff));
            return 1f / (1f + tau / dt);
        }
    }

    public sealed class OneEuroVector2
    {
        readonly float minCutoff, beta, dCutoff;
        Vector2 value, derivative;
        bool initialized;

        public OneEuroVector2(float minCutoff = 1.8f, float beta = 4.0f, float dCutoff = 1.0f)
        {
            this.minCutoff = Mathf.Max(.01f, minCutoff);
            this.beta = Mathf.Max(0f, beta);
            this.dCutoff = Mathf.Max(.01f, dCutoff);
        }

        public void Reset()
        {
            initialized = false;
            value = derivative = Vector2.zero;
        }

        public Vector2 Filter(Vector2 sample, float dt)
        {
            if (!Finite(sample)) return initialized ? value : Vector2.zero;
            if (!initialized || dt <= 1e-5f || float.IsNaN(dt) || float.IsInfinity(dt))
            {
                initialized = true;
                value = sample;
                derivative = Vector2.zero;
                return value;
            }

            Vector2 rawDerivative = (sample - value) / dt;
            float aD = OneEuroScalar.Alpha(dCutoff, dt);
            derivative += aD * (rawDerivative - derivative);
            float cutoff = minCutoff + beta * derivative.magnitude;
            float a = OneEuroScalar.Alpha(cutoff, dt);
            value += a * (sample - value);
            return value;
        }

        static bool Finite(Vector2 v) =>
            !float.IsNaN(v.x) && !float.IsInfinity(v.x) && !float.IsNaN(v.y) && !float.IsInfinity(v.y);
    }

    public sealed class OneEuroVector3
    {
        readonly float minCutoff, beta, dCutoff;
        Vector3 value, derivative;
        bool initialized;

        public OneEuroVector3(float minCutoff = 1.6f, float beta = 3.5f, float dCutoff = 1.0f)
        {
            this.minCutoff = Mathf.Max(.01f, minCutoff);
            this.beta = Mathf.Max(0f, beta);
            this.dCutoff = Mathf.Max(.01f, dCutoff);
        }

        public void Reset()
        {
            initialized = false;
            value = derivative = Vector3.zero;
        }

        public Vector3 Filter(Vector3 sample, float dt)
        {
            if (!Finite(sample)) return initialized ? value : Vector3.zero;
            if (!initialized || dt <= 1e-5f || float.IsNaN(dt) || float.IsInfinity(dt))
            {
                initialized = true;
                value = sample;
                derivative = Vector3.zero;
                return value;
            }

            Vector3 rawDerivative = (sample - value) / dt;
            float aD = OneEuroScalar.Alpha(dCutoff, dt);
            derivative += aD * (rawDerivative - derivative);
            float cutoff = minCutoff + beta * derivative.magnitude;
            float a = OneEuroScalar.Alpha(cutoff, dt);
            value += a * (sample - value);
            return value;
        }

        static bool Finite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsInfinity(v.x) &&
            !float.IsNaN(v.y) && !float.IsInfinity(v.y) &&
            !float.IsNaN(v.z) && !float.IsInfinity(v.z);
    }
}
