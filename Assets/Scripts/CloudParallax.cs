using System;
using System.Collections.Generic;
using UnityEngine;

namespace CatchTheFruit
{
    public class CloudParallax : MonoBehaviour
    {
        [Serializable]
        public class CloudLayer
        {
            public Transform cloudTransform;
            public float speed = 0.25f;
            public float bobAmplitude = 0.08f;
            public float bobFrequency = 0.6f;
            public float baseY;
            public float phaseOffset;
        }

        [SerializeField] private float wrapBoundaryX = 4.2f;
        [SerializeField] private List<CloudLayer> clouds = new List<CloudLayer>();

        public void SetWrapBoundaryX(float boundaryX)
        {
            wrapBoundaryX = Mathf.Max(2.5f, boundaryX);
        }

        private void Start()
        {
            for (int i = 0; i < clouds.Count; i++)
            {
                if (clouds[i].cloudTransform != null && Mathf.Approximately(clouds[i].baseY, 0f))
                {
                    clouds[i].baseY = clouds[i].cloudTransform.position.y;
                }
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            float time = Time.time;

            for (int i = 0; i < clouds.Count; i++)
            {
                CloudLayer layer = clouds[i];
                if (layer.cloudTransform == null) continue;

                Vector3 pos = layer.cloudTransform.position;
                pos.x += layer.speed * dt;
                pos.y = layer.baseY + Mathf.Sin(time * layer.bobFrequency + layer.phaseOffset) * layer.bobAmplitude;

                if (layer.speed > 0f && pos.x > wrapBoundaryX)
                {
                    pos.x = -wrapBoundaryX;
                }
                else if (layer.speed < 0f && pos.x < -wrapBoundaryX)
                {
                    pos.x = wrapBoundaryX;
                }

                layer.cloudTransform.position = pos;
            }
        }
    }
}
