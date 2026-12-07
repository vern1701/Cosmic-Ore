using CosmicOre.Numbers;
using NUnit.Framework;

namespace CosmicOre.Tests.EditMode
{
    public class NumberDisplaySettingsTests
    {
        [SetUp]
        public void SetUp()
        {
            NumberDisplaySettings.ResetToDefault();
        }

        [TearDown]
        public void TearDown()
        {
            NumberDisplaySettings.ResetToDefault();
        }

        [Test]
        public void DefaultMode_IsStandard()
        {
            Assert.AreEqual(NotationMode.Standard, NumberDisplaySettings.CurrentMode);
        }

        [Test]
        public void CycleNextMode_CyclesThroughAllThreeModes()
        {
            Assert.AreEqual(NotationMode.Scientific, NumberDisplaySettings.CycleNextMode());
            Assert.AreEqual(NotationMode.Engineering, NumberDisplaySettings.CycleNextMode());
            Assert.AreEqual(NotationMode.Standard, NumberDisplaySettings.CycleNextMode());
        }

        [Test]
        public void ToDisplayString_UsesSavedCurrentMode()
        {
            HyperDouble sample = ((HyperDouble)1.25) * HyperDouble.Pow10(7);

            NumberDisplaySettings.CurrentMode = NotationMode.Standard;
            Assert.AreEqual("12.500M", sample.ToDisplayString());

            NumberDisplaySettings.CurrentMode = NotationMode.Scientific;
            Assert.AreEqual("1.250e7", sample.ToDisplayString());

            NumberDisplaySettings.CurrentMode = NotationMode.Engineering;
            Assert.AreEqual("12.500e6", sample.ToDisplayString());
        }

        [Test]
        public void OnNotationModeChanged_FiresWhenModeChanges()
        {
            NotationMode received = NotationMode.Standard;
            int fireCount = 0;

            void Handler(NotationMode mode)
            {
                received = mode;
                fireCount++;
            }

            NumberDisplaySettings.OnNotationModeChanged += Handler;
            try
            {
                NumberDisplaySettings.CurrentMode = NotationMode.Scientific;
                Assert.AreEqual(1, fireCount);
                Assert.AreEqual(NotationMode.Scientific, received);

                // Setting the same mode again should not re-fire
                NumberDisplaySettings.CurrentMode = NotationMode.Scientific;
                Assert.AreEqual(1, fireCount);
            }
            finally
            {
                NumberDisplaySettings.OnNotationModeChanged -= Handler;
            }
        }
    }
}
