// WPF, а не WinForms: иначе Application и MessageBox конфликтуют.
global using Application = System.Windows.Application;
global using MessageBox = System.Windows.MessageBox;
