using System;
using System.Collections.Generic;
using System.Linq;

namespace VNET_REPORT_APIS.Utils;

public class PageUtils<T> : List<T>
{
	public int CurrentPage { get; private set; }

	public int TotalPages { get; private set; }

	public int PageSize { get; private set; }

	public int TotalCount { get; private set; }

	public bool HasPrevious => CurrentPage > 1;

	public bool HasNext => CurrentPage < TotalPages;

	public PageUtils(List<T> items, int count, int pageNumber, int pageSize)
	{
		TotalCount = count;
		PageSize = pageSize;
		CurrentPage = pageNumber;
		TotalPages = (int)Math.Ceiling((double)count / (double)pageSize);
		AddRange(items);
	}

	public static PageUtils<T> ToPageList(IQueryable<T> source, int pageNumber, int pageSize)
	{
		int count = source.Count();
		List<T> items = source.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();
		return new PageUtils<T>(items, count, pageNumber, pageSize);
	}
}
