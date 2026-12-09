using AutoMapper;
using AutoMapper.QueryableExtensions;

namespace Application.Extensions
{
    public static class AutoMapperExtensions
    {
        public static IMapper Mapper { get; set; } 

        public static T Map<T>(this object source)
        {
            return Mapper.Map<T>(source);
        }

        public static TTarget Map<TSource, TTarget>(this TSource source, TTarget destination)
        {
            return Mapper.Map(source, destination);
        }

        public static IQueryable<T> Project<T>(this IQueryable<object> source)
        {
            return source.ProjectTo<T>(Mapper.ConfigurationProvider);
        }
    }
}
