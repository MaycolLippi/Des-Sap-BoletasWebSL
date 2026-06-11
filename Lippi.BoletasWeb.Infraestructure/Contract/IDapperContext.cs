using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Lippi.BoletasWeb.Infraestructure.Contract
{
    public interface IDapperContext
    {
        IDbConnection GetDbConnection();
        IDbConnection GetSBOConnection();
        IDbConnection GetSigConnection();
    }
}
