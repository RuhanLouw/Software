using Core.dtos;
using EFDataAccessLibrary.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Core.Mapping
{
    public static class MapSerialNumberDTO
    {
        public static SerialNumber MapSerialnumberDTO(FetchSerialNumberDTO dto)
        {
            return new SerialNumber
            {
                SerialNo = dto.SerialNo,
                Pac = dto.Pac,
                Key = dto.DecryptedKey,
                SerialNumberFetched = false,
                SerialNumberWrittenToOTP = false,
                SyncStatus = false
            };
        }
    }
}
