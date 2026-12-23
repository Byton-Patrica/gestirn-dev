namespace GestirnDev
{
// Batch: the messages that are new or reworded in GCC 16 (the compiler bundled since 0.7). Chinese punctuation
// is now accepted as part of a name, so it shows up in different errors than the old "stray" ones.
// Messages arrive here after Normalize: curly quotes are already plain ' and ".
internal static partial class Hints
{
    private const string WideSymbol = "[；，（）：。！？、【】｛｝＝＋－＊／＜＞｜＆％＃《》—…·\"]";

    private static void AddBatchSix()
    {
        // ---------------------------------------------------------------- Chinese punctuation
        C(@"^extended character .+ is not valid in an identifier", (m, ctx) => StrayHint(ctx), "extended character \" is not valid in an identifier");
        C(@"^'[^']*" + WideSymbol + @"[^']*' was not declared in this scope", (m, ctx) => StrayHint(ctx), "'max（1' was not declared in this scope");
        C(@"^unable to find numeric literal operator 'operator""""\s*" + WideSymbol, (m, ctx) => StrayHint(ctx), "unable to find numeric literal operator 'operator\"\"；'");
        R(@"^unable to find numeric literal operator '(.+)'", "unable to find numeric literal operator 'operator\"\"abc'",
          "The letters stuck to a number are not a suffix C++ knows.", "数字后面紧跟的字母不是 C++ 认识的后缀。",
          "Put a space or an operator between the number and the name, or remove the letters.", "在数字和名字之间加上空格或运算符，或删掉多余的字母。");

        // ---------------------------------------------------------------- the standard library
        C(@"^'(\w+)' is not a member of 'std'", (m, ctx) =>
        {
            string name = m.Groups[1].Value, header;
            if (!HeaderOf.TryGetValue(name, out header))
                return new[] { "std has nothing called '" + name + "'.", "std 里没有叫 '" + name + "' 的东西。",
                               "Check the spelling and the upper/lower case (push_back, size, begin).", "检查拼写和大小写（push_back、size、begin 等）。" };
            return new[] { "std::" + name + " isn't known: its header isn't included.", "编译器还不认识 std::" + name + "：它的头文件没有包含。",
                           "Add #include <" + header + ">.", "请加上 #include <" + header + ">。" };
        }, "'cout' is not a member of 'std'");
        R(@"^no matching function for call to '(push_back|push_front|emplace_back|insert|erase|resize)\((.*)\)'", "no matching function for call to 'push_back(const char [2])'",
          "{1} doesn't accept these arguments ({2}).", "{1} 不接收这样的参数（{2}）。",
          "The element type of the container decides what you may add: a vector<int> takes ints, a vector<string> takes strings.", "容器的元素类型决定了能放什么：vector<int> 只能放整数，vector<string> 才能放字符串。");

        // ---------------------------------------------------------------- types
        R(@"^overflow in conversion from '(.+?)' to '(.+?)' changes value from '(.+?)' to '(.+?)'", "overflow in conversion from 'int' to 'char' changes value from '300' to '44' [-Woverflow]",
          "{3} doesn't fit into a {2}; it becomes {4}.", "{3} 超出了 {2} 能存的范围，实际存进去的是 {4}。",
          "Use a bigger type (int, long long) or a smaller value.", "换一个更大的类型（int、long long），或改小数值。");
        R(@"^cannot bind non-const lvalue reference of type '(.+)' to an rvalue of type '(.+)'", "cannot bind non-const lvalue reference of type 'int&' to an rvalue of type 'int'",
          "A reference ({1}) needs a variable, but it got a plain value.", "引用（{1}）必须绑定到一个变量，这里给的是一个临时值。",
          "Store the value in a variable first, or declare the parameter const {1}.", "先把值存进变量再传，或者把参数声明成 const 引用。");
        R(@"^forming reference to reference type '(.+)'", "forming reference to reference type 'int (&)[3]'",
          "A reference to a reference can't be formed. This usually follows newer syntax compiled with an old standard.", "不能对引用再取引用，通常是在旧标准下用了新语法引起的。",
          "Look at the first warning; set the C++ standard to c++11 or newer in Settings > Compiler.", "看第一条警告；在 设置 > 编译器 里把 C++ 标准设为 c++11 或更新。");
        R(@"^wrong number of template arguments \((\d+), should be at least (\d+)\)", "wrong number of template arguments (1, should be at least 2)",
          "The template needs {2} type(s) inside < >, but has {1}.", "尖括号 < > 里需要 {2} 个类型，你写了 {1} 个。",
          "For example map<string, int> needs both the key and the value type.", "比如 map<string, int>，键和值的类型都要写。");
        R(@"^narrowing conversion of '(.+)' from '(.+)' to '(.+)'", "narrowing conversion of '-1' from 'int' to 'long long unsigned int' [-Wnarrowing]",
          "{1} can't become a {3} without losing its value.", "{1} 变成 {3} 类型会丢失原来的值。",
          "Use a value or a type that fits. An array size must not be negative.", "换成放得下的值或类型。数组长度不能是负数。");
        R(@"^size '(.+)' of array '(.+)' is negative", "size '-1' of array 'a' is negative",
          "Array {2} is given a negative length ({1}).", "数组 {2} 的长度是负数（{1}）。",
          "Use a length of at least 1.", "长度至少要是 1。");
        R(@"^uninitialized '(.+)'(?: \[-fpermissive\])?", "uninitialized 'const a' [-fpermissive]",
          "'{1}' must be given a value where it is declared.", "'{1}' 在声明时必须给初值。",
          "A const variable or object needs an initial value: const A a = A(); or add a constructor.", "const 变量或对象要在声明时赋值，或给类写一个构造函数。");
        R(@"^initialization of '(.+)' from incompatible pointer type '(.+)'", "initialization of 'char *' from incompatible pointer type 'int *' [-Wincompatible-pointer-types]",
          "A {2} pointer is being stored in a {1} pointer: they point to different types.", "把 {2} 指针放进了 {1} 指针：两者指向的类型不同。",
          "Make both pointer types the same.", "让两边的指针类型一致。");
        R(@"^initializer-string for '(.+)' is too long", "initializer-string for 'char [3]' is too long [-fpermissive]",
          "The text doesn't fit into {1} (a string also needs one place for the ending \\0).", "字符串放不进 {1}（结尾的 \\0 还要占一个位置）。",
          "Make the array at least one bigger than the number of characters.", "数组长度至少要比字符数多 1。");
        R(@"^'(.+)' must have either zero or one argument", "'int A::operator+(int, int)' must have either zero or one argument",
          "In {1} the left operand is the object itself, so a member operator takes one parameter less.", "在 {1} 里，左边的操作数就是对象自己，所以成员运算符要少一个参数。",
          "Write int operator+(int b) inside the class, or make it a function outside the class.", "在类里写 int operator+(int b)，或者写成类外面的普通函数。");
        R(@"^'(.+)' must have exactly one argument", "'std::ostream& A::operator<<(std::ostream&, const A&)' must have exactly one argument",
          "{1} is written inside the class, where the left side is already the object.", "{1} 写在了类里面，左边已经固定是对象自己。",
          "For cout << obj, write operator<< outside the class (or as friend).", "想支持 cout << 对象，要把 operator<< 写在类外面（或声明为 friend）。");

        C(@"^no match for 'operator>>' \(operand types are '(.*ostream.*?)' and", (m, ctx) => new[]
        {
            "Printing uses <<, not >>.", "输出要用 <<，这里写成了 >>。",
            "Write cout << x; (>> is for cin).", "写成 cout << x;（>> 是给 cin 读入用的）。",
        }, "no match for 'operator>>' (operand types are 'std::ostream' and 'int')");

        // ---------------------------------------------------------------- structure
        R(@"^(?:init-statement in selection statements|structured bindings|extended initializer lists) (?:only|are only) available with", "init-statement in selection statements only available with '-std=c++17' or '-std=gnu++17' [-Wc++17-extensions]",
          "This line reads as newer C++ syntax than the standard you are building with.", "这一行按语法看是更新标准才有的写法。",
          "If you didn't mean to use new syntax, look for a missing ) ] or ; here; otherwise choose a newer standard in Settings > Compiler.", "如果不是有意用新语法，检查这里是不是少了 ) ] 或 ;；否则在 设置 > 编译器 里换更新的标准。");
        R(@"^empty structured binding declaration|^structured binding declaration cannot have type '(.+)'", "empty structured binding declaration",
          "The [ ] here is read as C++17 'auto [a, b]' syntax, usually because an array is written the wrong way round.", "这里的 [ ] 被当成了 C++17 的 auto [a, b] 写法，多半是数组的写法放反了。",
          "Write the brackets after the name: int a[3];", "方括号要写在名字后面：int a[3];");
        R(@"^cannot declare '::main' to be a global variable", "cannot declare '::main' to be a global variable",
          "main is written like a variable: the parentheses are missing.", "main 被写成了变量：少了括号。",
          "Write int main() { ... }", "写成 int main() { ... }");
        R(@"^'(#\w+)' without '(#\w+)'", "'#endif' without '#if'",
          "{1} has no matching {2} before it.", "{1} 前面没有配对的 {2}。",
          "Delete the extra {1}, or add the missing {2}.", "删掉多余的 {1}，或补上缺的 {2}。");
        R(@"^no macro name given in '(#\w+)' directive", "no macro name given in '#define' directive",
          "{1} needs a name after it.", "{1} 后面缺少名字。",
          "Write e.g. #define N 100", "例如写成 #define N 100");

        // ---------------------------------------------------------------- warnings
        R(@"^ignoring '(#pragma[^']*?)\s*'", "ignoring '#pragma foo ' [-Wunknown-pragmas]",
          "The compiler doesn't know '{1}' and skips it.", "编译器不认识 '{1}'，已忽略。",
          "Check the spelling, or delete the line.", "检查拼写，或删掉这一行。");
        R(@"^empty parentheses were disambiguated as a function declaration", "empty parentheses were disambiguated as a function declaration [-Wvexing-parse]",
          "A line like 'A a();' declares a function, it does not create an object.", "像 A a(); 这样的写法是声明了一个函数，并没有创建对象。",
          "Remove the empty parentheses: A a;", "去掉空括号：A a;");
        R(@"^comparison of constant '(.+)' with boolean expression is always (true|false)", "comparison of constant '2' with boolean expression is always false [-Wbool-compare]",
          "A true/false result is compared with {1}, so the answer is always {2}.", "把一个真/假结果和 {1} 比较，结果永远是 {2}。",
          "A comparison only gives 0 or 1. For a range write 0 < a && a < 5.", "比较的结果只有 0 或 1。判断范围要写 0 < a && a < 5。");
        R(@"^comparison with string literal results in unspecified behavior", "comparison with string literal results in unspecified behavior [-Waddress]",
          "== between a char pointer and \"text\" compares addresses, not the text.", "用 == 比较字符指针和字符串，比的是地址而不是内容。",
          "Use strcmp(a, \"text\") == 0, or make the variable a std::string.", "用 strcmp(a, \"text\") == 0，或者把变量改成 std::string。");
        R(@"^infinite recursion detected", "infinite recursion detected [-Winfinite-recursion]",
          "The function always calls itself again, so it never finishes.", "这个函数无论如何都会再调用自己，永远结束不了。",
          "Add a condition that returns without recursing.", "加一个不再递归、直接返回的条件。");
        R(@"^call to 'gets' declared with attribute warning", "call to 'gets' declared with attribute warning: Using gets() is always unsafe - use fgets() instead [-Wattribute-warning]",
          "gets() can't limit how much it reads and may crash the program.", "gets() 无法限制读入长度，可能让程序崩溃。",
          "Use fgets(s, sizeof(s), stdin), or cin.getline / getline.", "改用 fgets(s, sizeof(s), stdin)，或 cin.getline / getline。");
        R(@"^expression does not compute the number of elements in this array", "expression does not compute the number of elements in this array; element type is 'int', not 'int*' [-Wsizeof-array-div]",
          "This division does not give the number of elements.", "这个除法算出来的不是数组元素个数。",
          "Write sizeof(a) / sizeof(a[0]).", "写成 sizeof(a) / sizeof(a[0])。");
        R(@"^comparison between two arrays", "comparison between two arrays [-Warray-compare]",
          "== between two arrays compares where they are, not what is in them.", "用 == 比较两个数组，比的是地址而不是内容。",
          "For char arrays use strcmp(a, b) == 0; otherwise compare element by element.", "字符数组用 strcmp(a, b) == 0；其他数组逐个元素比较。");
        R(@"^'(.+)' was hidden", "'virtual void B::f(int)' was hidden [-Woverloaded-virtual=]",
          "A function in the derived class hides {1} of the base class.", "派生类里的同名函数把基类的 {1} 盖住了。",
          "Use the same parameter list, or add 'using Base::name;' in the derived class.", "让参数列表一致，或在派生类里写 using 基类::函数名;。");
        R(@"^the address of '(.+)' will never be NULL", "the address of 'a' will never be NULL [-Waddress]",
          "{1} is an array or variable: its address is never 0, so the test is pointless.", "{1} 的地址永远不会是 0，这个判断没有意义。",
          "Compare the contents instead, e.g. a[0] == 0.", "应该比较内容，比如 a[0] == 0。");
        R(@"writing (\d+) bytes? into a region of size (\d+) overflows the destination", "'memcpy' writing 7 bytes into a region of size 3 overflows the destination [-Wstringop-overflow=]",
          "{1} bytes are written into space for only {2}: memory after it gets damaged.", "往只能放 {2} 字节的地方写了 {1} 字节，会破坏后面的内存。",
          "Make the array larger (remember the ending \\0) or copy less.", "把数组开大（别忘了结尾的 \\0），或少拷一些。");
    }
}
}
