using System.Collections;
using Mu3Library.Particle;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Mu3Library.Tests
{
    public class ParticleHandlerTests
    {
        private ParticleHandler _handler;
        private int _completed;

        [SetUp]
        public void SetUp()
        {
            Time.captureDeltaTime = 0.02f;
            _completed = 0;
        }

        [TearDown]
        public void TearDown()
        {
            Time.captureDeltaTime = 0f;
            Object.Destroy(_handler.gameObject);
        }

        [UnityTest]
        public IEnumerator Stop_DoesNotComplete_WhenTheParticlesItLeftEnd()
        {
            _handler = CreateHandler(CreateParticles("Effect"));
            _handler.Play();
            yield return WaitFrames(5);

            _handler.Stop(clear: false);
            Assert.That(_handler.IsAlive, Is.True, "The stop left particles.");
            yield return WaitForEnd();

            Assert.That(_completed, Is.Zero);
        }

        [UnityTest]
        public IEnumerator PlayAfterAStop_CompletesOnce(
            [Values] bool throughTheHandler, [Values] bool afterTheParticlesEnded)
        {
            _handler = CreateHandler(CreateParticles("Effect"));
            _handler.Play();
            yield return WaitFrames(5);
            _handler.Stop(clear: false);
            yield return afterTheParticlesEnded ? WaitForEnd() : WaitFrames(2);

            if (throughTheHandler)
            {
                _handler.Play();
            }
            else
            {
                _handler.ParticleSystem.Play();
            }

            yield return WaitForEnd();

            Assert.That(_completed, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator PlayAfterAStop_CompletesOnce_WhenOnlyChildrenEmit()
        {
            ParticleSystem root = CreateParticles("Effect");
            ParticleSystem.EmissionModule emission = root.emission;
            emission.enabled = false;
            CreateParticles("Child").transform.SetParent(root.transform);
            _handler = CreateHandler(root);
            _handler.Play();
            yield return WaitFrames(5);
            _handler.Stop();
            yield return WaitFrames(2);

            _handler.ParticleSystem.Play();
            yield return WaitForEnd();

            Assert.That(_completed, Is.EqualTo(1));
        }

        private ParticleHandler CreateHandler(ParticleSystem particles)
        {
            ParticleHandler handler = particles.gameObject.AddComponent<ParticleHandler>();
            handler.OnCompleted += () => _completed++;
            return handler;
        }

        // Emits for 0.2 seconds, and its particles live for 0.3.
        private static ParticleSystem CreateParticles(string name)
        {
            ParticleSystem particles = new GameObject(name).AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.duration = 0.2f;
            main.startLifetime = 0.3f;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 50f;
            return particles;
        }

        private static IEnumerator WaitFrames(int count)
        {
            for (int i = 0; i < count; i++)
            {
                yield return null;
            }
        }

        private IEnumerator WaitForEnd()
        {
            for (int i = 0; i < 100 && _handler.IsAlive; i++)
            {
                yield return null;
            }

            Assert.That(_handler.IsAlive, Is.False, "The particles ended.");
            yield return WaitFrames(2);
        }
    }
}
