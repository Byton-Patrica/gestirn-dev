namespace GestirnDev
{
// Batch: containers of references, incomplete types from missing headers, const methods, operator overloading,
// and a few warnings beginners meet often. Tried before the older batches.
internal static partial class Hints
{
    private static void AddBatchFive()
    {
        R(@"^forming pointer to reference type '(.+)'", "forming pointer to reference type 'int&'",
          "A container can't hold references: '{1}' is a reference type.", "容器里不能放引用：'{1}' 是引用类型。",
          "Store plain values (vector<int>) or pointers (vector<int*>) instead.", "改成存值（vector<int>）或存指针（vector<int*>）。");
        R(@"^no members matching '(.+)' in '(.+)'", "no members matching 'std::allocator<int&>::rebind<int&>' in 'class std::allocator<int&>'",
          "The compiler can't find '{1}' inside '{2}'. This usually follows an earlier error.", "编译器在 '{2}' 里找不到 '{1}'，通常是前面的错误引起的。",
          "Fix the first error in the list; this one goes away with it.", "先解决列表里的第一条错误，这条会跟着消失。");
        R(@"^using invalid field '(.+)'", "using invalid field 'std::vector<int&>::_M_impl'",
          "'{1}' can't be used because of an earlier error.", "因为前面的错误，'{1}' 没法使用。",
          "Fix the first error in the list; this one goes away with it.", "先解决列表里的第一条错误，这条会跟着消失。");
        R(@"^'(.+)' cannot be overloaded", "'void std::vector<int&>::push_back(const value_type&)' cannot be overloaded",
          "Two declarations of '{1}' clash. This usually follows an earlier error.", "'{1}' 的两个声明互相冲突，通常是前面的错误引起的。",
          "Fix the first error in the list; this one goes away with it.", "先解决列表里的第一条错误，这条会跟着消失。");
        R(@"^with '(.+)'$", "with '_Tp = int&'",
          "More detail about the error above: the types filled in are {1}.", "这是上一条错误的补充说明：代入的类型是 {1}。",
          "Read the error above; this line only lists the types involved.", "看上一条错误；这一行只是列出涉及的类型。");
        R(@"^(?:variable|aggregate) '(?:std::)?((?:i|o)?(?:f|string)stream) (\w+)' (?:has initializer but incomplete type|has incomplete type and cannot be defined)", "variable 'std::ifstream in' has initializer but incomplete type",
          "The type {1} isn't fully known (used for {2}): the header that defines it isn't included.", "类型 {1}（用于 {2}）编译器还不完全认识：定义它的头文件没有包含。",
          "ifstream / ofstream / fstream need #include <fstream>; stringstream needs #include <sstream>.", "ifstream / ofstream / fstream 需要 #include <fstream>；stringstream 需要 #include <sstream>。");
        R(@"^aggregate '(.+)' has incomplete type and cannot be defined", "aggregate 'std::array<int, 3> a' has incomplete type and cannot be defined",
          "The type of '{1}' is not fully known: the header that defines it isn't included.", "'{1}' 的类型不完整：定义它的头文件没有包含。",
          "Include its header, e.g. #include <array> for std::array.", "包含对应的头文件，比如 std::array 需要 #include <array>。");
        R(@"^operation on '(.+)' may be undefined", "operation on 'i' may be undefined [-Wsequence-point]",
          "{1} is changed and used in the same expression, so the result is unpredictable.", "{1} 在同一个表达式里既被修改又被使用，结果不可预料。",
          "Split it into separate statements, e.g. i++; and then use i.", "拆成几条语句，比如先 i++;，再使用 i。");
        R(@"^'(.+)' declared as function returning an array", "'f' declared as function returning an array",
          "A function can't return an array ({1}).", "函数不能返回数组（{1}）。",
          "Return a vector<int>, or a pointer, or pass the array in as a parameter and fill it.", "返回 vector<int> 或指针，或者把数组作为参数传进去再填写。");
        R(@"^declaration of '(.+)' as multidimensional array must have bounds for all dimensions except the first", "declaration of 'a' as multidimensional array must have bounds for all dimensions except the first",
          "Only the first size of the array {1} may be left out.", "数组 {1} 只有第一维的长度可以省略。",
          "Write int a[][2] = {...}; or give all sizes: int a[2][2].", "写成 int a[][2] = {...};，或把每一维都写全：int a[2][2]。");
        R(@"^'(.+)' declared as reference but not initialized", "'r' declared as reference but not initialized",
          "The reference {1} must be bound to a variable the moment it is declared.", "引用 {1} 在声明的同时就必须绑定到某个变量。",
          "Write int &r = a; (a reference can't be set up later).", "写成 int &r = a;（引用不能先声明、以后再绑定）。");
        R(@"^'(.+)' is not a pointer-to-object type", "'void*' is not a pointer-to-object type",
          "A pointer of type {1} can't be dereferenced: it doesn't say what it points to.", "类型为 {1} 的指针不能直接取值：它没说明自己指向什么类型。",
          "Cast it first: *(int*)p.", "先转换类型：*(int*)p。");
        R(@"^previously used here", "previously used here",
          "This is the earlier use of the same value (a note for the error above).", "这是前面同一个值第一次出现的位置（上一条错误的补充）。",
          "Every case value may appear only once in a switch: remove or change one of them.", "switch 里每个 case 的值只能出现一次：删掉或改掉其中一个。");
        R(@"^expected '([a-z]+|[(){}])' before numeric constant", "expected 'while' before numeric constant",
          "'{1}' is expected before this number: the statement before it isn't finished.", "这个数字前面应该有 '{1}'：它前面的语句还没写完。",
          "Look at the line above. A do { ... } needs while (condition); after the closing brace.", "看上面一行。do { ... } 的右括号后面必须有 while (条件);。");
        R(@"^left operand of comma operator has no effect", "left operand of comma operator has no effect [-Wunused-value]",
          "In a[1, 2] the comma keeps only the last value, so it means a[2].", "a[1, 2] 里的逗号只保留最后一个值，等于 a[2]。",
          "Index a two-dimensional array with a[1][2].", "二维数组要写成 a[1][2]。");
        R(@"^comparisons like '(.+)' do not have their mathematical meaning", "comparisons like 'X<=Y<=Z' do not have their mathematical meaning [-Wparentheses]",
          "'{1}' doesn't mean 'in between'. The first comparison gives 0 or 1, and that is compared with the last number.", "'{1}' 不是“在两者之间”的意思：前一个比较得到 0 或 1，再拿它去和后面的数比。",
          "Write two comparisons joined with &&: 0 < a && a < 5.", "拆成两个比较，用 && 连起来：0 < a && a < 5。");
        R(@"^assignment of member '(.+)' in read-only object", "assignment of member 'A::x' in read-only object",
          "A const method can't change the member {1}.", "const 成员函数不能修改成员 {1}。",
          "Remove const after the method's parentheses, or declare the member mutable.", "去掉函数括号后面的 const，或者把这个成员声明为 mutable。");
        R(@"^returning a value from a constructor", "returning a value from a constructor",
          "A constructor has no return value.", "构造函数没有返回值。",
          "Remove the value after return (or the whole return).", "去掉 return 后面的值（或整条 return）。");
        R(@"^destructors may not have parameters", "destructors may not have parameters",
          "A destructor takes no parameters.", "析构函数不能有参数。",
          "Write ~A() { ... } with empty parentheses.", "写成 ~A() { ... }，括号里留空。");
        R(@"^'(.+)' must take either zero or one argument", "'int A::operator+(int, int)' must take either zero or one argument",
          "In {1} the left operand is the object itself, so a member operator takes one parameter less.", "在 {1} 里，左边的操作数就是对象自己，所以成员运算符要比普通写法少一个参数。",
          "Write int operator+(int b) inside the class, or move it out of the class as a function with two parameters.", "在类里写 int operator+(int b)，或者把它移到类外面写成带两个参数的普通函数。");
        R(@"^invalid new-expression of abstract class type '(.+)'", "invalid new-expression of abstract class type 'B'",
          "{1} is an abstract class (it has a pure virtual function = 0), so no object of it can be created.", "{1} 是抽象类（有纯虚函数 = 0），不能创建它的对象。",
          "Create an object of a derived class that implements every pure virtual function.", "创建一个派生类的对象，并让派生类实现所有纯虚函数。");
        R(@"^cannot derive from 'final' base '(.+)' in derived type '(.+)'", "cannot derive from 'final' base 'B' in derived type 'D'",
          "{1} is marked final, so {2} can't inherit from it.", "{1} 被标成了 final，{2} 不能继承它。",
          "Remove final from {1}, or don't derive from it.", "去掉 {1} 的 final，或者不要继承它。");
    }
}
}
