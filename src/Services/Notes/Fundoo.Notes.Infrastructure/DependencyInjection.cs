using Fundoo.Notes.Application.Interfaces;
using Fundoo.Notes.Infrastructure.Data;
using Fundoo.Notes.Infrastructure.Persistence;
using Fundoo.Notes.Infrastructure.Persistence.Repositories;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Fundoo.Notes.Infrastructure
{
    public static class DependencyInjection
    {
        public static IServiceCollection AddNotesInfrastructure(this IServiceCollection services, IConfiguration configuration)
        {
            var redisConnection = configuration.GetConnectionString("Redis") ?? "localhost:6379";

            //AddStackExchangeRedisCache(...) adds the Redis - backed cache service, so classes that request IDistributedCache receive a Redis implementation.
            services.AddStackExchangeRedisCache(options =>
            {
                options.Configuration = redisConnection;
                options.InstanceName = "FundooNotes:";
            });

            services.AddSingleton<NotesDbConnectionFactory>();
            services.AddScoped<INoteRepository, NoteRepository>();
            services.AddScoped<ILabelRepository, LabelRepository>();
            services.AddScoped<INoteCache, RedisNoteCache>();

            return services;
        }
    }
}
