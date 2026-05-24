using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
// Se estiver usando .NET Core / .NET 5+, instale o pacote NuGet "Microsoft.Data.SqlClient"
using Microsoft.Data.SqlClient;
using System.IO;

namespace SistemaDistribuido
{
    public static class DatabaseHelper
    {
        public static string GetConnectionString()
        {
            return ConfigurationManager.ConnectionStrings["VendasDB"].ConnectionString;
        }

        public static SqlConnection GetConnection()
        {
            return new SqlConnection(GetConnectionString());
        }
    }
}