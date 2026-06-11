using Lippi.BoletasWeb.Infraestructure.Contract;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Lippi.BoletasWeb.Infraestructure.Implement
{
    public class DapperContext : IDapperContext
    {
        private readonly string _connectionString;
        private readonly string _sboConnectionString;
        private readonly string _sigConnectionstring;
        public DapperContext(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("DefaultConnection");
            _sboConnectionString = configuration.GetConnectionString("SBO_Lippi");
            _sigConnectionstring = configuration.GetConnectionString("SIG");
        }
        public IDbConnection GetDbConnection()
        {
            return new SqlConnection(_connectionString);
        }
        public IDbConnection GetSBOConnection()
        {
            return new SqlConnection(_sboConnectionString);
        }
        public IDbConnection GetSigConnection()
        {
            return new SqlConnection(_sigConnectionstring);
        }
    }
}
