using System;
using FriendPeanut.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace FriendPeanut.IntegrationTests.DependencyInjection
{
    public class DependencyInjectionTests
    {
        [Fact]
        public void Services_ShouldResolve_ApplicationDbContext()
        {
            var services = new ServiceCollection();
            services.AddDbContext<ApplicationDbContext>(options => 
                options.UseInMemoryDatabase("TestDb_" + Guid.NewGuid().ToString()));
            
            var provider = services.BuildServiceProvider();
            var context = provider.GetService<IApplicationDbContext>();
            
            Assert.NotNull(context);
            Assert.IsType<ApplicationDbContext>(context);
        }
    }
}
