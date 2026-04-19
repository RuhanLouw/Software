using Core.Classes;
using MathNet.Numerics;
using MathNet.Numerics.IntegralTransforms;
using RtlSdrManager;
using RtlSdrManager.Types;
using Serilog;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Dynamic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Core.Adapters
{
    public class RTLSDRAdapter
    {
        private readonly uint _centerFrequency;
        private readonly uint _sampleRateHz;
        private readonly int _numSamples;

        public RTLSDRAdapter(uint centerFrequency, uint bandwidth, uint sampleRate, int numSamples)
        {
            _centerFrequency = centerFrequency;
            _sampleRateHz = sampleRate;
            _numSamples = numSamples;
        }

        public FrequencyAndPowerLevels getPowerAndFrequency()
        {
            var timer = new Stopwatch();
            timer.Start();

            var result = GetPeakFrequency();

            timer.Stop();
            Log.Information($"Total time taken to sample and average power levels: {timer.Elapsed}");

            return new FrequencyAndPowerLevels
            {
                CenterFrequency = result.CenterFrequency,
                PowerLevels = result.PowerLevels
            };
        }

        public FrequencyAndPowerLevels getAveragePeakRFFrequency()
        {
            List<FrequencyAndPowerLevels> list = new List<FrequencyAndPowerLevels>();
            var timer = new Stopwatch();
            timer.Start();

            for (int i = 0; i < 3; i++)
            {
                list.Add(GetPeakFrequency());
            }

            long totalFreq = 0;
            long totalPower = 0;

            foreach (var item in list)
            {
                totalFreq += item.CenterFrequency;
                totalPower += item.PowerLevels;
            }


            timer.Stop();
            Log.Information($"Total time taken to sample and average power levels: {timer.Elapsed}");

            return new FrequencyAndPowerLevels
            {
                CenterFrequency = totalFreq / list.Count,
                PowerLevels = (totalPower / list.Count)
            };
        }


        private FrequencyAndPowerLevels GetPeakFrequency()
        {
            var manager = RtlSdrDeviceManager.Instance;
            try
            {
                manager.OpenManagedDevice(0, "dongle");
            }
            catch (Exception ex)
            {
                Log.Error($"Unable to connect to the dongle");
                Log.Error(ex.ToString());
            }

            manager["dongle"].CenterFrequency = new Frequency { Hz = _centerFrequency };
            manager["dongle"].SampleRate = new Frequency { Hz = _sampleRateHz };
            manager["dongle"].TunerGainMode = TunerGainModes.Manual;
            manager["dongle"].AGCMode = AGCModes.Disabled;
            manager["dongle"].TunerGain = 0.9;
            manager["dongle"].ResetDeviceBuffer();

            var samples = new List<IQData>();
            while (samples.Count < _numSamples)
            {
                var readSamples = manager["dongle"].ReadSamples(_numSamples);
                samples.AddRange(readSamples);
            }

            System.Numerics.Complex[] complexSamples = new System.Numerics.Complex[samples.Count];
            for (int i = 0; i < samples.Count; i++)
            {
                complexSamples[i] = new System.Numerics.Complex(samples[i].I, samples[i].Q);
            }

            try
            {
                manager.CloseAllManagedDevice();
            }
            catch
            {
                Log.Error($"Unable to disconnect from the dongle");
            }

            return CalculatePSD(complexSamples, _sampleRateHz, _centerFrequency);
        }


        private FrequencyAndPowerLevels CalculatePSD(System.Numerics.Complex[] complexData, double samplingFrequency, uint centerfrequency)
        {
            Fourier.Forward(complexData);
            var psd = complexData.Select(x => x.MagnitudeSquared()).ToArray();


            // Frequency axis values
            var frequencies = Fourier.FrequencyScale(complexData.Length, samplingFrequency);

            for (int i = 0; i < frequencies.Length; i++)
            {
                frequencies[i] = frequencies[i] + (int)centerfrequency;
            }

            double maxpower = 0;
            double freq = 0;

            for (int i = 0; i < frequencies.Length; i++)
            {
                if (psd[i] > maxpower && frequencies[i] != (int)_centerFrequency)
                {
                    maxpower = psd[i];
                    freq = frequencies[i];
                }
            }

            return new FrequencyAndPowerLevels
            {
                CenterFrequency = (int)freq,
                PowerLevels = (int)(10 * Math.Log10(maxpower / 1_000_000))
            };
        }
    }

}
