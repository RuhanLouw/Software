using Core.Classes;

namespace Core.Helpers
{
    public static class RTL_SDRHelper
    {
        public static long CalculateFrequencyOffsetWithoutTemperatureCompensation(FrequencyAndPowerLevels frequencyAndPowerLevels, int centerFrequency, float temperature)
        {
            var temperatureoffset = Convert.ToInt64(su_crystal_get_temp_freq_compensation(temperature, (uint)centerFrequency));
            var temp = centerFrequency - (frequencyAndPowerLevels.CenterFrequency);
            return temp - temperatureoffset;
            //return temp;
        }


        #region Temperature offset calculations
        private const int TEMPERATURE_AMOUNT_OF_SAMPLES = 19;

        private const int LOOKUP_ARRAY_TEMP = 0;
        private const int LOOKUP_ARRAY_FREQ = 1;
        private const int MATCH_MODE_LOW_EQUAL = 0;
        private const int MATCH_MODE_HIGH_EQUAL = 1;


        private static float[,] fCrystalProfile = {
                                                    {-19.96f,-0.563f},
                                                    {-14.97f,1.515f},
                                                    {-9.95f,    2.969f},
                                                    {-4.96f,    3.863f},
                                                    {0.04f,    4.278f},
                                                    {5.06f,    4.227f},
                                                    {10.08f,    3.742f},
                                                    {15.04f,    3.001f},
                                                    {20.08f,    2.013f},
                                                    {25.06f,    0.981f},
                                                    {30.08f,    -0.165f},
                                                    {35.05f,    -1.334f},
                                                    {40.03f,    -2.358f},
                                                    {45.09f,    -3.244f},
                                                    {50.07f,    -3.915f},
                                                    {55.06f,    -4.239f},
                                                    {60.06f,    -4.248f},
                                                    {65.09f,    -3.91f},
                                                    {70.07f,    -2.949f},
                                                  };
        private static float su_crystal_ppm_to_freq(uint u32frequency, float fppm)
        {
            return (float)(u32frequency * fppm / 1e6);
        }

        private static float su_crystal_get_temp_freq_compensation(float fTemperature, uint u32frequency)
        {
            float fTemp1, fTemp2, fFreq1, fFreq2, fFreqOffset;


            fTemp1 = su_crystal_xlookup(fTemperature, LOOKUP_ARRAY_TEMP, MATCH_MODE_LOW_EQUAL);
            fTemp2 = su_crystal_xlookup(fTemperature, LOOKUP_ARRAY_TEMP, MATCH_MODE_HIGH_EQUAL);

            fFreq1 = su_crystal_xlookup(fTemperature, LOOKUP_ARRAY_FREQ, MATCH_MODE_LOW_EQUAL);
            fFreq2 = su_crystal_xlookup(fTemperature, LOOKUP_ARRAY_FREQ, MATCH_MODE_HIGH_EQUAL);

            if (fTemperature != fTemp1)
            {
                //calculate the interpolation
                fFreqOffset = fFreq1 + (fTemperature - fTemp1) * (fFreq2 - fFreq1) / (fTemp2 - fTemp1);
                fFreqOffset = su_crystal_ppm_to_freq(u32frequency, fFreqOffset);
            }
            else
            {
                fFreqOffset = su_crystal_ppm_to_freq(u32frequency, fFreq1);
            }

            return fFreqOffset;
        }

        private static float su_crystal_xlookup(float fLookupValue, int u8LookupArray, int u8MatchMode)
        {
            float[] u8ptr = { fCrystalProfile[0, 0], fCrystalProfile[0, 1] };
            float fReturnData = 0;

            for (int u8Index = 0; u8Index < TEMPERATURE_AMOUNT_OF_SAMPLES; u8Index++)
            {
                if (u8MatchMode == MATCH_MODE_LOW_EQUAL)
                {
                    if (fLookupValue < u8ptr[0])
                    {
                        if (u8LookupArray == LOOKUP_ARRAY_TEMP)
                        {
                            fReturnData = fCrystalProfile[u8Index - 1, 0];
                        }
                        else
                        {
                            fReturnData = fCrystalProfile[u8Index - 1, 1];
                        }
                        break;
                    }
                    else if (fLookupValue == u8ptr[0])
                    {
                        if (u8LookupArray == LOOKUP_ARRAY_TEMP)
                        {
                            fReturnData = u8ptr[0];
                        }
                        else
                        {
                            fReturnData = u8ptr[1];
                        }
                        break;
                    }
                }
                if (u8MatchMode == MATCH_MODE_HIGH_EQUAL)
                {
                    if (fLookupValue <= u8ptr[0])
                    {
                        if (u8LookupArray == LOOKUP_ARRAY_TEMP)
                        {
                            fReturnData = u8ptr[0];
                        }
                        else
                        {
                            fReturnData = u8ptr[1];
                        }
                        break;
                    }
                }
                if (u8Index < TEMPERATURE_AMOUNT_OF_SAMPLES - 1)
                {
                    u8ptr = new float[] { fCrystalProfile[u8Index + 1, 0], fCrystalProfile[u8Index + 1, 1] };
                }
            }
            return fReturnData;
        }
        #endregion
    }
}
