using System.Text;
using System.Collections.Generic;
using System;
using System.Linq;

namespace QaConsole;

// Deliberately unsorted usings and poor formatting for format_and_organize / document_cleanup.
public static class Messy
{
public static   int   Sum( List<int> values ){
          return values.Sum( );
    }
        public static string Join(IEnumerable<string>   parts)=>string.Join(",",parts);
}
