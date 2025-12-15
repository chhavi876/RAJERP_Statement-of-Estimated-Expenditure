using Microsoft.Owin;
using Owin;

[assembly: OwinStartupAttribute(typeof(RAJERP_SOEE.Startup))]
namespace RAJERP_SOEE
{
    public partial class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            ConfigureAuth(app);
        }
    }
}
